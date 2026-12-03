using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class NoteServiceTests
{
  private static async Task<(CampaignWorld World, Guid Campaign, StoryEntry Entry)> StartAsync(bool dmOnly = false)
  {
    CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day", DmOnly: dmOnly));
    return (world, id, entry);
  }

  [Fact]
  public async Task MembersAddNotesAndEveryoneSeesThemWithAuthor()
  {
    (CampaignWorld world, Guid id, StoryEntry entry) = await StartAsync();
    await using CampaignWorld _ = world;

    await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "alice says hi");
    await world.As(CampaignWorld.DmId).Notes.AddAsync(id, entry.Id, "dm says hi");

    StoryEntry seenByBob = Assert.Single(await world.As(CampaignWorld.BobId).Story.ListAsync(id));
    Assert.Equal(["alice", "dm"], seenByBob.Notes.Select(note => note.Author!.UserName).Order());
  }

  [Fact]
  public async Task PlayersCannotAddNotesToDmOnlyEntriesAndOutsidersToNone()
  {
    (CampaignWorld world, Guid id, StoryEntry entry) = await StartAsync(dmOnly: true);
    await using CampaignWorld _ = world;

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "peek"));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Notes.AddAsync(id, entry.Id, "peek"));
    await world.As(CampaignWorld.DmId).Notes.AddAsync(id, entry.Id, "fine");
  }

  [Fact]
  public async Task OnlyTheAuthorEditsANoteTheDmIncluded()
  {
    (CampaignWorld world, Guid id, StoryEntry entry) = await StartAsync();
    await using CampaignWorld _ = world;
    EntryNote note = await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "first");

    EntryNote edited = await world.As(CampaignWorld.AliceId).Notes.EditAsync(id, note.Id, "second");

    Assert.Equal("second", edited.Text);
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.BobId).Notes.EditAsync(id, note.Id, "mine"));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.DmId).Notes.EditAsync(id, note.Id, "mine"));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Notes.EditAsync(id, note.Id, "mine"));
  }

  [Fact]
  public async Task AuthorAndDmDeleteNotesOtherPlayersCannot()
  {
    (CampaignWorld world, Guid id, StoryEntry entry) = await StartAsync();
    await using CampaignWorld _ = world;
    EntryNote first = await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "one");
    EntryNote second = await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "two");

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.BobId).Notes.DeleteAsync(id, first.Id));
    await world.As(CampaignWorld.AliceId).Notes.DeleteAsync(id, first.Id);
    await world.As(CampaignWorld.DmId).Notes.DeleteAsync(id, second.Id);

    Assert.Empty(Assert.Single(await world.As(CampaignWorld.DmId).Story.ListAsync(id)).Notes);
  }

  [Fact]
  public async Task PlayerCannotReachNotesOfDmOnlyEntries()
  {
    (CampaignWorld world, Guid id, StoryEntry entry) = await StartAsync();
    await using CampaignWorld _ = world;
    EntryNote note = await world.As(CampaignWorld.DmId).Notes.AddAsync(id, entry.Id, "dm");
    await world.As(CampaignWorld.DmId).Story.UpdateAsync(id, entry.Id, new StoryEntryUpdate(DmOnly: true));

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Notes.DeleteAsync(id, note.Id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Notes.EditAsync(id, note.Id, "x"));
  }

  [Fact]
  public async Task ArchivedCampaignRefusesNoteWritesAndBlankTextIsRefused()
  {
    (CampaignWorld world, Guid id, StoryEntry entry) = await StartAsync();
    await using CampaignWorld _ = world;
    EntryNote note = await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "one");
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, " "));

    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "late"));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Notes.EditAsync(id, note.Id, "late"));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Notes.DeleteAsync(id, note.Id));
  }
}
