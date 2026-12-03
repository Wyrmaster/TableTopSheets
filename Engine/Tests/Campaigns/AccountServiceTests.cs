using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class AccountServiceTests
{
  [Fact]
  public async Task DeletionIsRefusedWhileDmAndTheMessageListsTheCampaigns()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    await world.As(CampaignWorld.DmId).Campaigns.CreateAsync("Second", null);

    RuleViolationException problem = await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Account.DeleteAsync());

    Assert.Contains("'Lost Mine'", problem.Message);
    Assert.Contains("'Second'", problem.Message);
    await using TableTopSheetsContext read = world.Read();
    Assert.True(await read.Users.AnyAsync(entry => entry.Id == CampaignWorld.DmId));
  }

  [Fact]
  public async Task APendingHandoverStillBlocksTheDeletion()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Account.DeleteAsync());
  }

  [Fact]
  public async Task DeletionWorksAfterTheHandoverIsAccepted()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Handover.AcceptAsync(id);

    await world.As(CampaignWorld.DmId).Account.DeleteAsync();

    await using TableTopSheetsContext read = world.Read();
    Assert.False(await read.Users.AnyAsync(entry => entry.Id == CampaignWorld.DmId));
    Assert.Equal(CampaignRoleEnum.Dm, (await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id)).Role);
    Assert.Empty(await read.CampaignMembers.ToListAsync());
  }

  [Fact]
  public async Task DeletionWorksAfterTheCampaignIsDeleted()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Archived);
    await world.As(CampaignWorld.DmId).Campaigns.DeleteAsync(id);

    await world.As(CampaignWorld.DmId).Account.DeleteAsync();

    await using TableTopSheetsContext read = world.Read();
    Assert.False(await read.Users.AnyAsync(entry => entry.Id == CampaignWorld.DmId));
  }

  [Fact]
  public async Task APlayerDeletesTheAccountWithCharactersMembershipsAndNotes()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    Guid character = await world.AddCharacterAsync(CampaignWorld.AliceId);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day"));
    await world.As(CampaignWorld.AliceId).Members.AttachAsync(id, character);
    await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "note");
    await world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "private");
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await world.As(CampaignWorld.AliceId).Account.DeleteAsync();

    await using TableTopSheetsContext read = world.Read();
    Assert.False(await read.Users.AnyAsync(user => user.Id == CampaignWorld.AliceId));
    Assert.False(await read.Characters.AnyAsync(entry => entry.Id == character));
    Assert.Equal(CampaignWorld.BobId, Assert.Single(await read.CampaignMembers.ToListAsync()).UserId);
    Assert.Empty(await read.CampaignCharacters.ToListAsync());
    Assert.Empty(await read.EntryNotes.ToListAsync());
    Assert.Empty(await read.PrivateNotes.ToListAsync());
    Assert.Empty(await read.HandoverProposals.ToListAsync());
    Assert.Single(await read.StoryEntries.ToListAsync());
    Assert.Single(await read.Campaigns.ToListAsync());
  }

  [Fact]
  public async Task InviteHistorySurvivesADeletedUser()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token);

    await world.As(CampaignWorld.AliceId).Account.DeleteAsync();

    IReadOnlyList<InviteInfo> invites = await world.As(CampaignWorld.DmId).Invites.ListAsync(id);
    Assert.Equal(InviteStatusEnum.Used, Assert.Single(invites).Status);
  }
}
