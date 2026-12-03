using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class CampaignServiceTests
{
  #region Creating and reading

  [Fact]
  public async Task CreatedCampaignIsADraftAndTheCreatorIsDm()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();

    Campaign campaign = await world.As(CampaignWorld.AliceId).Campaigns.CreateAsync("  Curse of Strahd ", null);

    Assert.Equal("Curse of Strahd", campaign.Name);
    Assert.Equal(CampaignStatusEnum.Draft, campaign.Status);
    Assert.Equal(CampaignWorld.AliceId, campaign.DmUserId);
    CampaignDetails details = await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(campaign.Id);
    Assert.Equal(CampaignRoleEnum.Dm, details.Role);
    Assert.Equal("alice", details.DmName);
  }

  [Theory]
  [InlineData("")]
  [InlineData("   ")]
  public async Task BlankNameIsRefused(string name)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Campaigns.CreateAsync(name, null));
  }

  [Fact]
  public async Task ListShowsRoleStatusAndPlayerCountAndNothingForOutsiders()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    await world.As(CampaignWorld.AliceId).Campaigns.CreateAsync("Alice runs this", null);

    IReadOnlyList<CampaignListItem> alice = await world.As(CampaignWorld.AliceId).Campaigns.ListAsync();
    IReadOnlyList<CampaignListItem> outsider = await world.As(CampaignWorld.OutsiderId).Campaigns.ListAsync();

    Assert.Equal(2, alice.Count);
    CampaignListItem played = alice.Single(entry => entry.Campaign.Id == id);
    Assert.Equal(CampaignRoleEnum.Player, played.Role);
    Assert.Equal(CampaignStatusEnum.Active, played.Campaign.Status);
    Assert.Equal(2, played.PlayerCount);
    Assert.Equal("dm", played.DmName);
    Assert.Equal(CampaignRoleEnum.Dm, alice.Single(entry => entry.Campaign.Id != id).Role);
    Assert.Empty(outsider);
  }

  [Fact]
  public async Task GetIsForMembersOnly()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);

    CampaignDetails player = await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id);

    Assert.Equal(CampaignRoleEnum.Player, player.Role);
    Assert.Equal(1, player.PlayerCount);
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Campaigns.GetAsync(id));
  }

  #endregion

  #region Updating

  [Fact]
  public async Task DmChangesNameAndDescriptionPlayersCannot()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);

    Campaign changed = await world.As(CampaignWorld.DmId).Campaigns.UpdateAsync(id, new CampaignUpdate("New name", "New text"));

    Assert.Equal("New name", changed.Name);
    Assert.Equal("New text", changed.Description);
    await Assert.ThrowsAsync<CampaignForbiddenException>(
      () => world.As(CampaignWorld.AliceId).Campaigns.UpdateAsync(id, new CampaignUpdate("Mine now")));
    await Assert.ThrowsAsync<CampaignNotFoundException>(
      () => world.As(CampaignWorld.OutsiderId).Campaigns.UpdateAsync(id, new CampaignUpdate("Mine now")));
    await Assert.ThrowsAsync<RuleViolationException>(
      () => world.As(CampaignWorld.DmId).Campaigns.UpdateAsync(id, new CampaignUpdate("  ")));
  }

  [Fact]
  public async Task ArchivedCampaignCannotBeEdited()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Archived);

    RuleViolationException problem = await Assert.ThrowsAsync<RuleViolationException>(
      () => world.As(CampaignWorld.DmId).Campaigns.UpdateAsync(id, new CampaignUpdate("Late")));

    Assert.Contains("archived", problem.Message);
  }

  #endregion

  #region Lifecycle

  [Theory]
  [InlineData(CampaignStatusEnum.Draft, "start", true)]
  [InlineData(CampaignStatusEnum.Draft, "archive", false)]
  [InlineData(CampaignStatusEnum.Draft, "reactivate", false)]
  [InlineData(CampaignStatusEnum.Active, "start", false)]
  [InlineData(CampaignStatusEnum.Active, "archive", true)]
  [InlineData(CampaignStatusEnum.Active, "reactivate", false)]
  [InlineData(CampaignStatusEnum.Archived, "start", false)]
  [InlineData(CampaignStatusEnum.Archived, "archive", false)]
  [InlineData(CampaignStatusEnum.Archived, "reactivate", true)]
  public async Task OnlyTheThreeTransitionsExist(CampaignStatusEnum from, string action, bool allowed)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(from);

    Task<Campaign> Run(Guid user) => Transition(world.As(user).Campaigns, action, id);

    if (allowed)
    {
      Assert.NotEqual(from, (await Run(CampaignWorld.DmId)).Status);
    }
    else
    {
      await Assert.ThrowsAsync<RuleViolationException>(() => Run(CampaignWorld.DmId));
    }
  }

  [Theory]
  [InlineData("start")]
  [InlineData("archive")]
  [InlineData("reactivate")]
  public async Task OnlyTheDmChangesTheStatus(string action)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => Transition(world.As(CampaignWorld.AliceId).Campaigns, action, id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => Transition(world.As(CampaignWorld.OutsiderId).Campaigns, action, id));
  }

  [Fact]
  public async Task ArchivingRevokesOpenInvitesAndReactivatingDoesNotBringThemBack()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite invite = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);
    await world.As(CampaignWorld.DmId).Campaigns.ReactivateAsync(id);

    IReadOnlyList<InviteInfo> invites = await world.As(CampaignWorld.DmId).Invites.ListAsync(id);
    Assert.Equal(InviteStatusEnum.Revoked, Assert.Single(invites).Status);
    InvitePreview preview = await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(invite.Token);
    Assert.Equal(InviteStatusEnum.Revoked, preview.Status);
  }

  [Fact]
  public async Task ArchivingKeepsAnAlreadyExpiredInviteExpired()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite invite = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 1);
    world.Time.Advance(TimeSpan.FromDays(2));

    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);

    Assert.Equal(InviteStatusEnum.Expired, (await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(invite.Token)).Status);
  }

  [Fact]
  public async Task InviteOfADeletedCampaignIsNotFound()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite invite = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);
    await world.As(CampaignWorld.DmId).Campaigns.DeleteAsync(id);

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(invite.Token));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Invites.AcceptAsync(invite.Token));
  }

  [Fact]
  public async Task ArchivingWithdrawsAPendingHandoverProposal()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);

    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);

    await using TableTopSheetsContext read = world.Read();
    Assert.Empty(await read.HandoverProposals.ToListAsync());
  }

  private static Task<Campaign> Transition(ICampaignService service, string action, Guid id) => action switch
  {
    "start" => service.StartAsync(id),
    "archive" => service.ArchiveAsync(id),
    _ => service.ReactivateAsync(id),
  };

  #endregion

  #region Deleting

  [Theory]
  [InlineData(CampaignStatusEnum.Draft)]
  [InlineData(CampaignStatusEnum.Active)]
  public async Task OnlyAnArchivedCampaignCanBeDeleted(CampaignStatusEnum status)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(status);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Campaigns.DeleteAsync(id));

    await using TableTopSheetsContext read = world.Read();
    Assert.True(await read.Campaigns.AnyAsync(entry => entry.Id == id));
  }

  [Fact]
  public async Task OnlyTheDmDeletes()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Archived, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.AliceId).Campaigns.DeleteAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Campaigns.DeleteAsync(id));
  }

  [Fact]
  public async Task DeleteRemovesEverythingInTheCampaignButNoCharacter()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    Guid character = await world.AddCharacterAsync(CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Members.AttachAsync(id, character);
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day one"));
    await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "I was there");
    await world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "secret");
    await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);
    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);

    await world.As(CampaignWorld.DmId).Campaigns.DeleteAsync(id);

    await using TableTopSheetsContext read = world.Read();
    Assert.Empty(await read.Campaigns.ToListAsync());
    Assert.Empty(await read.CampaignMembers.ToListAsync());
    Assert.Empty(await read.CampaignCharacters.ToListAsync());
    Assert.Empty(await read.StoryEntries.ToListAsync());
    Assert.Empty(await read.EntryNotes.ToListAsync());
    Assert.Empty(await read.PrivateNotes.ToListAsync());
    Assert.Empty(await read.CampaignInvites.ToListAsync());
    Assert.Empty(await read.HandoverProposals.ToListAsync());
    Assert.True(await read.Characters.AnyAsync(entry => entry.Id == character));
    Assert.Empty(await world.As(CampaignWorld.AliceId).Campaigns.ListAsync());
  }

  #endregion
}
