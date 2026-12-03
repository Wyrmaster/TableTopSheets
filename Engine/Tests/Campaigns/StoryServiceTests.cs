using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class StoryServiceTests
{
  [Fact]
  public async Task EntriesAreListedNewestFirstByDate()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    CampaignSuite dm = world.As(CampaignWorld.DmId);
    await dm.Story.CreateAsync(id, new StoryEntryInput("Old", Date: new DateOnly(2026, 1, 5)));
    await dm.Story.CreateAsync(id, new StoryEntryInput("Newest", Date: new DateOnly(2026, 3, 1)));
    await dm.Story.CreateAsync(id, new StoryEntryInput("Middle", Date: new DateOnly(2026, 2, 1)));

    IReadOnlyList<StoryEntry> entries = await world.As(CampaignWorld.AliceId).Story.ListAsync(id);

    Assert.Equal(["Newest", "Middle", "Old"], entries.Select(entry => entry.Title));
  }

  [Fact]
  public async Task DateDefaultsToTodayAndTextKeepsItsLineBreaks()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);

    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day", "line 1\nline 2"));

    Assert.Equal(DateOnly.FromDateTime(world.Time.GetUtcNow().UtcDateTime), entry.Date);
    Assert.Equal("line 1\nline 2", entry.Text);
  }

  [Fact]
  public async Task DmOnlyEntriesAreNeverReturnedToPlayers()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    CampaignSuite dm = world.As(CampaignWorld.DmId);
    await dm.Story.CreateAsync(id, new StoryEntryInput("Public"));
    StoryEntry secret = await dm.Story.CreateAsync(id, new StoryEntryInput("Secret", DmOnly: true));
    await dm.Notes.AddAsync(id, secret.Id, "dm note on a secret");

    IReadOnlyList<StoryEntry> forPlayer = await world.As(CampaignWorld.AliceId).Story.ListAsync(id);
    IReadOnlyList<StoryEntry> forDm = await dm.Story.ListAsync(id);

    Assert.Equal("Public", Assert.Single(forPlayer).Title);
    Assert.Equal(2, forDm.Count);
    Assert.Equal("dm note on a secret", Assert.Single(forDm.Single(entry => entry.DmOnly).Notes).Text);
  }

  [Fact]
  public async Task MarkingAnEntryDmOnlyHidesItAndItsNotesAndUnmarkingShowsThemAgain()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    CampaignSuite dm = world.As(CampaignWorld.DmId);
    StoryEntry entry = await dm.Story.CreateAsync(id, new StoryEntryInput("Day"));
    await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "my note");

    await world.As(CampaignWorld.DmId).Story.UpdateAsync(id, entry.Id, new StoryEntryUpdate(DmOnly: true));
    Assert.Empty(await world.As(CampaignWorld.AliceId).Story.ListAsync(id));

    await world.As(CampaignWorld.DmId).Story.UpdateAsync(id, entry.Id, new StoryEntryUpdate(DmOnly: false));
    StoryEntry shown = Assert.Single(await world.As(CampaignWorld.AliceId).Story.ListAsync(id));
    Assert.Equal("my note", Assert.Single(shown.Notes).Text);
  }

  [Fact]
  public async Task OutsidersGetNotFoundPlayersCannotWrite()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day"));
    CampaignSuite alice = world.As(CampaignWorld.AliceId);
    CampaignSuite outsider = world.As(CampaignWorld.OutsiderId);

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => outsider.Story.ListAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => outsider.Story.CreateAsync(id, new StoryEntryInput("x")));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => alice.Story.CreateAsync(id, new StoryEntryInput("x")));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => alice.Story.UpdateAsync(id, entry.Id, new StoryEntryUpdate("x")));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => alice.Story.DeleteAsync(id, entry.Id));
  }

  [Theory]
  [InlineData(CampaignStatusEnum.Draft, true)]
  [InlineData(CampaignStatusEnum.Active, true)]
  [InlineData(CampaignStatusEnum.Archived, false)]
  public async Task StatusMatrixOfWriting(CampaignStatusEnum status, bool allowed)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Draft);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Prepared"));
    await world.SetStatusAsync(id, status);
    CampaignSuite dm = world.As(CampaignWorld.DmId);

    Func<Task>[] writes =
    [
      () => dm.Story.CreateAsync(id, new StoryEntryInput("New")),
      () => dm.Story.UpdateAsync(id, entry.Id, new StoryEntryUpdate("Changed")),
      () => dm.Story.DeleteAsync(id, entry.Id),
    ];

    foreach (Func<Task> write in writes)
    {
      if (allowed)
      {
        await write();
      }
      else
      {
        await Assert.ThrowsAsync<RuleViolationException>(write);
      }
    }
  }

  [Fact]
  public async Task ArchivedCampaignStaysReadable()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day"));
    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);

    Assert.Single(await world.As(CampaignWorld.AliceId).Story.ListAsync(id));
  }

  [Fact]
  public async Task TitleIsRequiredAndAnIdOfAnotherCampaignReachesNothing()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid first = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    Guid second = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(first, new StoryEntryInput("Day"));
    CampaignSuite dm = world.As(CampaignWorld.DmId);

    await Assert.ThrowsAsync<RuleViolationException>(() => dm.Story.CreateAsync(first, new StoryEntryInput(" ")));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => dm.Story.UpdateAsync(second, entry.Id, new StoryEntryUpdate("x")));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => dm.Story.DeleteAsync(second, entry.Id));
  }
}
