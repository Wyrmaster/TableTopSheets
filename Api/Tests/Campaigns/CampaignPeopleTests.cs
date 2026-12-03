using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Invites, members, handover and account deletion, including what must not leak and the unchanged character routes
/// </summary>
public sealed class CampaignPeopleTests(ApiFactory factory): IClassFixture<ApiFactory>
{
  private static readonly string[] ForbiddenKeys = ["passwordHash", "email", "tokenHash", "externalSubject", "externalIssuer"];

  #region Invites

  [Fact]
  public async Task TheLinkIsInTheCreationAnswerOnlyAndNeverInLists()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();

    CreatedInviteDto created = await dm.InviteAsync(campaign.Id);

    Assert.StartsWith("/invite/", created.Path);
    string raw = await dm.RawAsync($"/api/campaigns/{campaign.Id}/invites");
    Assert.DoesNotContain(created.TokenOf(), raw);
    Assert.Contains(created.Invite.Label, raw);
    foreach (string key in ForbiddenKeys)
    {
      Assert.DoesNotContain(key, raw, StringComparison.OrdinalIgnoreCase);
    }

    string hash = await StoredHashAsync(created.Invite.Id);
    Assert.DoesNotContain(hash, raw);
    Assert.DoesNotContain(hash, JsonOf(created));
  }

  [Fact]
  public async Task PreviewOfANonMemberShowsOnlyTheTwoNamesAndOnlyWhileOpen()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient stranger = await factory.UserAsync("stranger");
    CampaignDto campaign = await dm.CreateCampaignAsync("Secret Name");
    CreatedInviteDto created = await dm.InviteAsync(campaign.Id);

    string open = await stranger.RawAsync($"/api/invites/{created.TokenOf()}");
    Assert.Contains("Secret Name", open);
    using (JsonDocument document = JsonDocument.Parse(open))
    {
      Assert.Equal(
        ["campaignName", "dmName", "status"],
        document.RootElement
          .EnumerateObject()
          .Select(property => property.Name)
          .Order());
    }

    Assert.DoesNotContain(campaign.Id.ToString(), open);
    Assert.DoesNotContain("A start", open);

    await dm.SendAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/invites/{created.Invite.Id}");
    InvitePreviewDto revoked = await stranger.GetAsync<InvitePreviewDto>($"/api/invites/{created.TokenOf()}");
    Assert.Equal(new InvitePreviewDto(InviteStatusEnum.Revoked, null, null), revoked);
    Assert.Equal(HttpStatusCode.NotFound, await stranger.StatusAsync(HttpMethod.Get, "/api/invites/nonsense"));
  }

  [Fact]
  public async Task AcceptingWorksOnceAndNeverForMembers()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient first = await factory.UserAsync("first");
    ApiClient second = await factory.UserAsync("second");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CreatedInviteDto created = await dm.InviteAsync(campaign.Id);

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/invites/{created.TokenOf()}/accept"));
    CampaignDto joined = await (await first.SendAsync(HttpMethod.Post, $"/api/invites/{created.TokenOf()}/accept")).ReadAsync<CampaignDto>();

    Assert.Equal(CampaignRoleEnum.Player, joined.Role);
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await second.StatusAsync(HttpMethod.Post, $"/api/invites/{created.TokenOf()}/accept"));
    Assert.Equal(HttpStatusCode.Forbidden, await first.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}/invites"));
    Assert.Equal(HttpStatusCode.Forbidden, await first.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/invites", new CreateInviteDto()));
    Assert.Equal(HttpStatusCode.NotFound, await second.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}/invites"));
  }

  [Fact]
  public async Task AcceptingWithAnotherUsersCharacterIsRefused()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    ApiClient other = await factory.UserAsync("other");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto foreign = await other.CreateDraftAsync();
    CreatedInviteDto created = await dm.InviteAsync(campaign.Id);

    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{created.TokenOf()}/accept", new AcceptInviteDto(foreign.Id)));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}"));
  }

  #endregion

  #region Members and characters

  [Fact]
  public async Task MembersListHasCharactersButNoUserSecrets()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto character = await player.CreateDraftAsync("Thorin");
    await player.JoinAsync(dm, campaign.Id, character.Id);

    string raw = await dm.RawAsync($"/api/campaigns/{campaign.Id}/members");

    IReadOnlyList<CampaignMemberDto> members = await dm.ListAsync<CampaignMemberDto>($"/api/campaigns/{campaign.Id}/members");
    Assert.Equal([CampaignRoleEnum.Dm, CampaignRoleEnum.Player], members.Select(entry => entry.Role));
    Assert.Equal("Thorin", Assert.Single(members[1].Characters).Name);
    foreach (string key in ForbiddenKeys)
    {
      Assert.DoesNotContain(key, raw, StringComparison.OrdinalIgnoreCase);
    }
  }

  [Fact]
  public async Task AttachDetachAndTheCampaignsOfACharacter()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);
    CharacterStateDto mine = await player.CreateDraftAsync("Mine");
    CharacterStateDto dms = await dm.CreateDraftAsync("DMs");

    Assert.Equal(HttpStatusCode.NoContent, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{mine.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{dms.Id}"));
    Assert.Equal(campaign.Id, Assert.Single(await player.ListAsync<CharacterCampaignDto>($"/api/characters/{mine.Id}/campaigns")).Id);
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Get, $"/api/characters/{mine.Id}/campaigns"));

    Assert.Equal(HttpStatusCode.NoContent, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/characters/{mine.Id}"));
    Assert.Empty(await player.ListAsync<CharacterCampaignDto>($"/api/characters/{mine.Id}/campaigns"));
  }

  [Fact]
  public async Task LeavingAndRemovingKeepTheCharactersUsable()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient leaver = await factory.UserAsync("leaver");
    ApiClient removed = await factory.UserAsync("removed");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto leaverCharacter = await leaver.CreateDraftAsync();
    CharacterStateDto removedCharacter = await removed.CreateDraftAsync();
    await leaver.JoinAsync(dm, campaign.Id, leaverCharacter.Id);
    await removed.JoinAsync(dm, campaign.Id, removedCharacter.Id);

    Assert.Equal(HttpStatusCode.Forbidden, await leaver.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/{await removed.UserIdAsync()}"));
    Assert.Equal(HttpStatusCode.NoContent, await leaver.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/me"));
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/{await removed.UserIdAsync()}"));

    Assert.Equal(HttpStatusCode.NotFound, await leaver.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}"));
    Assert.Equal(leaverCharacter.Id, (await leaver.GetAsync<CharacterStateDto>($"/api/characters/{leaverCharacter.Id}")).Id);
    Assert.Equal(removedCharacter.Id, (await removed.GetAsync<CharacterStateDto>($"/api/characters/{removedCharacter.Id}")).Id);
    Assert.Empty(await leaver.ListAsync<CharacterCampaignDto>($"/api/characters/{leaverCharacter.Id}/campaigns"));
  }

  [Fact]
  public async Task ACampaignGivesTheDmNoAccessToAPlayersCharacter()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto character = await player.CreateDraftAsync();
    await player.JoinAsync(dm, campaign.Id, character.Id);

    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Get, $"/api/characters/{character.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Get, $"/api/characters/{character.Id}/sheet"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Patch, $"/api/characters/{character.Id}", new UpdateCharacterDto { Name = "Hacked" }));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/characters/{character.Id}"));
    PagedResult<CharacterSummaryDto> list = await dm.GetAsync<PagedResult<CharacterSummaryDto>>("/api/characters");
    Assert.DoesNotContain(list.Items, entry => entry.Id == character.Id);
    Assert.Equal(character.Name, (await player.GetAsync<CharacterStateDto>($"/api/characters/{character.Id}")).Name);
  }

  #endregion

  #region Handover

  [Fact]
  public async Task HandoverSwapsTheRolesAndVoidsTheOldInvites()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);
    CreatedInviteDto old = await dm.InviteAsync(campaign.Id);
    Guid playerId = await player.UserIdAsync();

    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(playerId)));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await dm.UserIdAsync())));
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(playerId)));

    Assert.True((await player.ListAsync<CampaignSummaryDto>("/api/campaigns")).Single().HandoverOffered);
    Assert.Equal(playerId, (await player.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Handover?.ToUserId);
    Assert.Equal(HttpStatusCode.Forbidden, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept"));
    Assert.Equal(HttpStatusCode.NoContent, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept"));

    Assert.Equal(CampaignRoleEnum.Dm, (await player.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Role);
    Assert.Equal(CampaignRoleEnum.Player, (await dm.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Role);
    Assert.Equal(HttpStatusCode.Forbidden, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/archive"));
    Assert.Equal(InviteStatusEnum.Revoked, (await dm.GetAsync<InvitePreviewDto>($"/api/invites/{old.TokenOf()}")).Status);
  }

  [Fact]
  public async Task DeclineAndWithdrawRemoveTheProposal()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);
    Guid playerId = await player.UserIdAsync();

    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(playerId));
    Assert.Equal(HttpStatusCode.NoContent, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/decline"));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(playerId));
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/handover"));

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept"));
    Assert.Null((await dm.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Handover);
  }

  #endregion

  #region Account

  [Fact]
  public async Task DeletingTheAccountIsRefusedWhileDmAndListsTheCampaigns()
  {
    ApiClient dm = await factory.UserAsync("dm");
    await dm.CreateCampaignAsync("Blocking Campaign");

    using HttpResponseMessage response = await dm.SendAsync(HttpMethod.Delete, "/api/users/me");

    Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    Assert.Contains("Blocking Campaign", await response.Content.ReadAsStringAsync());
    Assert.Equal(HttpStatusCode.OK, await dm.StatusAsync(HttpMethod.Get, "/api/users/me"));
  }

  [Fact]
  public async Task APlayerDeletesTheAccountAndTheTokenStopsWorking()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto character = await player.CreateDraftAsync();
    await player.JoinAsync(dm, campaign.Id, character.Id);

    Assert.Equal(HttpStatusCode.NoContent, await player.StatusAsync(HttpMethod.Delete, "/api/users/me"));

    Assert.Equal(HttpStatusCode.Unauthorized, await player.StatusAsync(HttpMethod.Get, "/api/users/me"));
    Assert.DoesNotContain(await dm.ListAsync<CampaignMemberDto>($"/api/campaigns/{campaign.Id}/members"), entry => entry.Role == CampaignRoleEnum.Player);
  }

  #endregion

  #region Helpers

  private async Task<string> StoredHashAsync(Guid inviteId)
  {
    using IServiceScope scope = factory.Services.CreateScope();
    TableTopSheetsContext context = scope.ServiceProvider.GetRequiredService<TableTopSheetsContext>();
    return await context.CampaignInvites
      .Where(entry => entry.Id == inviteId)
      .Select(entry => entry.TokenHash)
      .SingleAsync();
  }

  private static string JsonOf(object value) => JsonSerializer.Serialize(value, ApiClient.Json);

  #endregion
}
