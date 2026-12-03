using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class PrivateNoteServiceTests
{
  [Fact]
  public async Task OnlyTheAuthorSeesAPrivateNoteTheDmIncluded()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "alice only");
    await world.As(CampaignWorld.DmId).PrivateNotes.AddAsync(id, "dm only");

    Assert.Equal("alice only", Assert.Single(await world.As(CampaignWorld.AliceId).PrivateNotes.ListAsync(id)).Text);
    Assert.Equal("dm only", Assert.Single(await world.As(CampaignWorld.DmId).PrivateNotes.ListAsync(id)).Text);
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).PrivateNotes.ListAsync(id));
  }

  [Fact]
  public async Task NotesOfOthersCannotBeEditedOrDeletedAndLookNonExistent()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    PrivateNote note = await world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "mine");

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.DmId).PrivateNotes.EditAsync(id, note.Id, "x"));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.DmId).PrivateNotes.DeleteAsync(id, note.Id));

    PrivateNote edited = await world.As(CampaignWorld.AliceId).PrivateNotes.EditAsync(id, note.Id, "still mine");
    Assert.Equal("still mine", edited.Text);
    await world.As(CampaignWorld.AliceId).PrivateNotes.DeleteAsync(id, note.Id);
    Assert.Empty(await world.As(CampaignWorld.AliceId).PrivateNotes.ListAsync(id));
  }

  [Fact]
  public async Task ArchivedCampaignKeepsPrivateNotesReadableButNotEditable()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    PrivateNote note = await world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "mine");
    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);

    Assert.Single(await world.As(CampaignWorld.AliceId).PrivateNotes.ListAsync(id));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "late"));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).PrivateNotes.EditAsync(id, note.Id, "late"));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).PrivateNotes.DeleteAsync(id, note.Id));
  }

  [Fact]
  public async Task NotesStayWithTheDmAfterAHandover()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).PrivateNotes.AddAsync(id, "old dm");
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Handover.AcceptAsync(id);

    Assert.Equal("old dm", Assert.Single(await world.As(CampaignWorld.DmId).PrivateNotes.ListAsync(id)).Text);
    Assert.Empty(await world.As(CampaignWorld.AliceId).PrivateNotes.ListAsync(id));
  }
}
