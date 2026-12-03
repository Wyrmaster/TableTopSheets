using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class HandoverServiceTests
{
  [Fact]
  public async Task ProposedPlayerSeesTheProposalOthersDoNot()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);

    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    Assert.Equal("alice", (await world.As(CampaignWorld.DmId).Campaigns.GetAsync(id)).Handover?.ToUserName);
    Assert.NotNull((await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id)).Handover);
    Assert.Null((await world.As(CampaignWorld.BobId).Campaigns.GetAsync(id)).Handover);
    Assert.True((await world.As(CampaignWorld.AliceId).Campaigns.ListAsync()).Single().HandoverOffered);
    Assert.False((await world.As(CampaignWorld.BobId).Campaigns.ListAsync()).Single().HandoverOffered);
  }

  [Fact]
  public async Task OnlyTheDmProposesAndOnlyToAnotherPlayerOfTheCampaign()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.AliceId).Handover.ProposeAsync(id, CampaignWorld.AliceId));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Handover.ProposeAsync(id, CampaignWorld.AliceId));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.DmId));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.OutsiderId));
  }

  [Fact]
  public async Task OnlyOneProposalIsPendingUntilItIsWithdrawnDeclinedOrAccepted()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.BobId));

    await world.As(CampaignWorld.DmId).Handover.WithdrawAsync(id);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.BobId);
    await world.As(CampaignWorld.BobId).Handover.DeclineAsync(id);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);
  }

  [Fact]
  public async Task NobodyButTheProposedPlayerAnswersAndNothingPendingIsRefused()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Handover.AcceptAsync(id));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Handover.WithdrawAsync(id));

    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.BobId).Handover.AcceptAsync(id));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.BobId).Handover.DeclineAsync(id));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.DmId).Handover.AcceptAsync(id));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.BobId).Handover.WithdrawAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Handover.AcceptAsync(id));
  }

  [Fact]
  public async Task DecliningDeletesTheProposalAndChangesNothingElse()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await world.As(CampaignWorld.AliceId).Handover.DeclineAsync(id);

    Assert.Equal(CampaignRoleEnum.Dm, (await world.As(CampaignWorld.DmId).Campaigns.GetAsync(id)).Role);
    Assert.Equal(CampaignRoleEnum.Player, (await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id)).Role);
    Assert.Null((await world.As(CampaignWorld.DmId).Campaigns.GetAsync(id)).Handover);
  }

  [Fact]
  public async Task ProposalsAreRefusedWhileArchived()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Archived, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId));
  }

  [Fact]
  public async Task AcceptingSwapsTheRolesAndAlwaysLeavesExactlyOneDm()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    Guid oldDmCharacter = await world.AddCharacterAsync(CampaignWorld.DmId, "Old DM hero");
    Guid newDmCharacter = await world.AddCharacterAsync(CampaignWorld.AliceId, "New DM hero");
    await world.As(CampaignWorld.DmId).Members.AttachAsync(id, oldDmCharacter);
    await world.As(CampaignWorld.AliceId).Members.AttachAsync(id, newDmCharacter);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await world.As(CampaignWorld.AliceId).Handover.AcceptAsync(id);

    Assert.Equal(CampaignRoleEnum.Dm, (await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id)).Role);
    Assert.Equal(CampaignRoleEnum.Player, (await world.As(CampaignWorld.DmId).Campaigns.GetAsync(id)).Role);
    IReadOnlyList<CampaignMemberInfo> members = await world.As(CampaignWorld.BobId).Members.ListAsync(id);
    Assert.Equal(CampaignWorld.AliceId, Assert.Single(members, entry => entry.Role == CampaignRoleEnum.Dm).UserId);
    Assert.Equal(2, members.Count(entry => entry.Role == CampaignRoleEnum.Player));
    Assert.Equal(["New DM hero"], members.Single(entry => entry.Role == CampaignRoleEnum.Dm).Characters.Select(entry => entry.Name));
    Assert.Equal(["Old DM hero"], members.Single(entry => entry.UserId == CampaignWorld.DmId).Characters.Select(entry => entry.Name));
    await using TableTopSheetsContext read = world.Read();
    Assert.Empty(await read.HandoverProposals.ToListAsync());
    Assert.Equal(2, await read.CampaignMembers.CountAsync());
  }

  [Fact]
  public async Task AfterTheHandoverTheOldDmLosesDmRightsAndInvitesAreVoid()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    CreatedInvite old = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    StoryEntry secret = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Secret", DmOnly: true));
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await world.As(CampaignWorld.AliceId).Handover.AcceptAsync(id);

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("x")));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id));
    Assert.Empty(await world.As(CampaignWorld.DmId).Story.ListAsync(id));
    Assert.Equal(secret.Id, Assert.Single(await world.As(CampaignWorld.AliceId).Story.ListAsync(id)).Id);
    Assert.Equal(InviteStatusEnum.Revoked, (await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(old.Token)).Status);
    await world.As(CampaignWorld.AliceId).Invites.CreateAsync(id, 7);
  }

  [Fact]
  public async Task NotesAndPrivateNotesOfBothStayWithTheirAuthors()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day"));
    EntryNote note = await world.As(CampaignWorld.DmId).Notes.AddAsync(id, entry.Id, "old dm note");
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Handover.AcceptAsync(id);

    // the old DM is a player now: edits the own note, but the new DM can delete it
    await world.As(CampaignWorld.DmId).Notes.EditAsync(id, note.Id, "still mine");
    await world.As(CampaignWorld.AliceId).Notes.DeleteAsync(id, note.Id);
  }
}
