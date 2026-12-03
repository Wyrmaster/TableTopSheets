using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class InviteServiceTests
{
  #region Creating

  [Theory]
  [InlineData(1)]
  [InlineData(7)]
  [InlineData(30)]
  public async Task InviteExpiresAfterTheChosenDays(int days)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);

    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, days);

    Assert.Equal(world.Time.GetUtcNow().UtcDateTime.AddDays(days), created.Invite.ExpiresAt);
    Assert.False(string.IsNullOrWhiteSpace(created.Token));
  }

  [Theory]
  [InlineData(0)]
  [InlineData(2)]
  [InlineData(365)]
  public async Task OtherDurationsAreRefused(int days)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Invites.CreateAsync(id, days));
  }

  [Theory]
  [InlineData(CampaignStatusEnum.Draft)]
  [InlineData(CampaignStatusEnum.Archived)]
  public async Task InvitesOnlyWhileActive(CampaignStatusEnum status)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(status);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7));
  }

  [Fact]
  public async Task OnlyTheDmManagesInvites()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.AliceId).Invites.CreateAsync(id, 7));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.AliceId).Invites.ListAsync(id));
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.AliceId).Invites.RevokeAsync(id, created.Invite.Id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Invites.CreateAsync(id, 7));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Invites.ListAsync(id));
  }

  [Fact]
  public async Task OnlyTheHashOfTheTokenIsStored()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);

    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    await using TableTopSheetsContext read = world.Read();
    CampaignInvite stored = await read.CampaignInvites.SingleAsync();
    Assert.NotEqual(created.Token, stored.TokenHash);
    Assert.DoesNotContain(created.Token, stored.TokenHash);
    Assert.Equal(64, stored.TokenHash.Length);
    Assert.DoesNotContain(created.Token, stored.Label);
    Assert.Matches("^[A-Za-z0-9_-]{43}$", created.Token);
  }

  [Fact]
  public async Task TokensAreUnique()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);

    CreatedInvite first = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    CreatedInvite second = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    Assert.NotEqual(first.Token, second.Token);
    Assert.Equal(2, (await world.As(CampaignWorld.DmId).Invites.ListAsync(id)).Count);
  }

  [Fact]
  public async Task MembersAndOpenInvitesTogetherStayWithinEightSeats()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid[] players = await Task.WhenAll(Enumerable.Range(0, 6).Select(index => world.AddUserAsync($"p{index}")));
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, players);

    await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7));
  }

  [Fact]
  public async Task RevokedAndExpiredInvitesFreeTheirSeat()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid[] players = await Task.WhenAll(Enumerable.Range(0, 6).Select(index => world.AddUserAsync($"p{index}")));
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, players);
    CampaignSuite dm = world.As(CampaignWorld.DmId);
    CreatedInvite revoked = await dm.Invites.CreateAsync(id, 1);
    await dm.Invites.CreateAsync(id, 1);
    await Assert.ThrowsAsync<RuleViolationException>(() => dm.Invites.CreateAsync(id, 7));

    await world.As(CampaignWorld.DmId).Invites.RevokeAsync(id, revoked.Invite.Id);
    await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    world.Time.Advance(TimeSpan.FromDays(2));
    await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
  }

  #endregion

  #region Listing and revoking

  [Fact]
  public async Task ListShowsTheStatusOfEveryInvite()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CampaignSuite dm = world.As(CampaignWorld.DmId);
    CreatedInvite expired = await dm.Invites.CreateAsync(id, 1);
    world.Time.Advance(TimeSpan.FromDays(2));
    CreatedInvite revoked = await dm.Invites.CreateAsync(id, 7);
    CreatedInvite used = await dm.Invites.CreateAsync(id, 7);
    await dm.Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.DmId).Invites.RevokeAsync(id, revoked.Invite.Id);
    await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(used.Token);

    IReadOnlyList<InviteInfo> list = await world.As(CampaignWorld.DmId).Invites.ListAsync(id);

    Dictionary<Guid, InviteStatusEnum> status = list.ToDictionary(entry => entry.Invite.Id, entry => entry.Status);
    Assert.Equal(InviteStatusEnum.Expired, status[expired.Invite.Id]);
    Assert.Equal(InviteStatusEnum.Revoked, status[revoked.Invite.Id]);
    Assert.Equal(InviteStatusEnum.Used, status[used.Invite.Id]);
    Assert.Equal(1, status.Values.Count(entry => entry == InviteStatusEnum.Open));
  }

  [Fact]
  public async Task OnlyAnOpenInviteCanBeRevoked()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    await world.As(CampaignWorld.DmId).Invites.RevokeAsync(id, created.Invite.Id);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Invites.RevokeAsync(id, created.Invite.Id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.DmId).Invites.RevokeAsync(id, Guid.NewGuid()));
  }

  #endregion

  #region Previewing

  [Fact]
  public async Task PreviewOfAnOpenInviteShowsOnlyTheTwoNames()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    InvitePreview preview = await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(created.Token);

    Assert.Equal(new InvitePreview(InviteStatusEnum.Open, "Lost Mine", "dm"), preview);
  }

  [Fact]
  public async Task PreviewOfAnUnknownTokenIsNotFound()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync("nonsense"));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(string.Empty));
  }

  [Theory]
  [InlineData("used", InviteStatusEnum.Used)]
  [InlineData("expired", InviteStatusEnum.Expired)]
  [InlineData("revoked", InviteStatusEnum.Revoked)]
  public async Task PreviewOfAnInviteThatIsNotOpenRevealsNoNames(string how, InviteStatusEnum status)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 1);
    await Spend(world, id, created, how);

    InvitePreview preview = await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(created.Token);

    Assert.Equal(new InvitePreview(status, null, null), preview);
  }

  #endregion

  #region Accepting

  [Fact]
  public async Task AcceptingMakesTheUserAPlayerAndUsesUpTheInvite()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    Campaign joined = await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token);

    Assert.Equal(id, joined.Id);
    Assert.Equal(CampaignRoleEnum.Player, (await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id)).Role);
    await using TableTopSheetsContext read = world.Read();
    CampaignInvite stored = await read.CampaignInvites.SingleAsync();
    Assert.Equal(CampaignWorld.AliceId, stored.UsedById);
    Assert.NotNull(stored.UsedAt);
  }

  [Fact]
  public async Task AnInviteWorksOnlyOnce()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token);

    RuleViolationException problem = await Assert.ThrowsAsync<RuleViolationException>(
      () => world.As(CampaignWorld.BobId).Invites.AcceptAsync(created.Token));

    Assert.Contains("already used", problem.Message);
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.BobId).Campaigns.GetAsync(id));
  }

  [Theory]
  [InlineData("expired", "expired")]
  [InlineData("revoked", "revoked")]
  public async Task ExpiredAndRevokedInvitesCannotBeAccepted(string how, string word)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 1);
    await Spend(world, id, created, how);

    RuleViolationException problem = await Assert.ThrowsAsync<RuleViolationException>(
      () => world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token));

    Assert.Contains(word, problem.Message);
  }

  [Fact]
  public async Task UnknownTokenIsNotFound()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Invites.AcceptAsync("nonsense"));
  }

  [Theory]
  [InlineData("dm")]
  [InlineData("player")]
  public async Task AMemberJoiningAgainDoesNotConsumeTheInvite(string who)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    Guid member = who == "dm" ? CampaignWorld.DmId : CampaignWorld.AliceId;

    RuleViolationException problem = await Assert.ThrowsAsync<RuleViolationException>(() => world.As(member).Invites.AcceptAsync(created.Token));

    Assert.Contains("already a member", problem.Message);
    Assert.Equal(InviteStatusEnum.Open, (await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(created.Token)).Status);
    await world.As(CampaignWorld.BobId).Invites.AcceptAsync(created.Token);
  }

  [Fact]
  public async Task EighthPlayerJoinsTheNinthIsRefusedAndTheInviteIsNotConsumed()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid[] players = await Task.WhenAll(Enumerable.Range(0, 7).Select(index => world.AddUserAsync($"p{index}")));
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, players);
    CreatedInvite eighth = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(eighth.Token);
    // eight players now; a further invite exists only because it was made before the campaign filled up
    CreatedInvite spare = await InsertInviteAsync(world, id);

    RuleViolationException problem = await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.BobId).Invites.AcceptAsync(spare.Token));

    Assert.Contains("full", problem.Message);
    Assert.Equal(InviteStatusEnum.Open, (await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(spare.Token)).Status);
  }

  [Fact]
  public async Task AcceptingCanBringAnOwnCharacter()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    Guid character = await world.AddCharacterAsync(CampaignWorld.AliceId, "Thorin");

    await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token, character);

    IReadOnlyList<CampaignMemberInfo> members = await world.As(CampaignWorld.DmId).Members.ListAsync(id);
    Assert.Equal("Thorin", Assert.Single(members.Single(entry => entry.UserId == CampaignWorld.AliceId).Characters).Name);
  }

  [Fact]
  public async Task AnotherUsersCharacterIsRefusedAndTheInviteStaysOpen()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);
    Guid foreign = await world.AddCharacterAsync(CampaignWorld.BobId);

    await Assert.ThrowsAsync<CharacterNotFoundException>(() => world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token, foreign));

    Assert.Equal(InviteStatusEnum.Open, (await world.As(CampaignWorld.OutsiderId).Invites.PreviewAsync(created.Token)).Status);
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id));
  }

  [Fact]
  public async Task ALeftPlayerCanJoinAgainWithANewInvite()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Members.LeaveAsync(id);
    CreatedInvite created = await world.As(CampaignWorld.DmId).Invites.CreateAsync(id, 7);

    await world.As(CampaignWorld.AliceId).Invites.AcceptAsync(created.Token);

    Assert.Equal(CampaignRoleEnum.Player, (await world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id)).Role);
  }

  #endregion

  #region Helpers

  private static async Task Spend(CampaignWorld world, Guid campaignId, CreatedInvite created, string how)
  {
    switch (how)
    {
      case "used":
        await world.As(CampaignWorld.BobId).Invites.AcceptAsync(created.Token);
        break;
      case "expired":
        world.Time.Advance(TimeSpan.FromDays(2));
        break;
      default:
        await world.As(CampaignWorld.DmId).Invites.RevokeAsync(campaignId, created.Invite.Id);
        break;
    }
  }

  /// <summary>
  ///   An open invite made directly in the database, past the seat check of the service
  /// </summary>
  private static async Task<CreatedInvite> InsertInviteAsync(CampaignWorld world, Guid campaignId)
  {
    string token = Guid.NewGuid().ToString("N");
    await using TableTopSheetsContext context = world.Read();
    CampaignInvite invite = new()
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      TokenHash = InviteToken.Hash(token),
      CreatedById = CampaignWorld.DmId,
      CreatedAt = world.Time.GetUtcNow().UtcDateTime,
      ExpiresAt = world.Time.GetUtcNow().UtcDateTime.AddDays(7),
    };
    context.CampaignInvites.Add(invite);
    await context.SaveChangesAsync();
    return new CreatedInvite(invite, token);
  }


  #endregion
}
