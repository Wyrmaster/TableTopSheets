using System.Net;
using System.Text.Json;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Campaigns, lifecycle, deletion and access (401, 403, 404) of every route group
/// </summary>
public sealed class CampaignRoutesTests(ApiFactory factory): IClassFixture<ApiFactory>
{
  private static readonly string Id = Guid.Empty.ToString();

  [Theory]
  [InlineData("GET", "/api/campaigns")]
  [InlineData("POST", "/api/campaigns")]
  [InlineData("GET", "/api/campaigns/{0}")]
  [InlineData("PATCH", "/api/campaigns/{0}")]
  [InlineData("DELETE", "/api/campaigns/{0}")]
  [InlineData("POST", "/api/campaigns/{0}/start")]
  [InlineData("POST", "/api/campaigns/{0}/archive")]
  [InlineData("POST", "/api/campaigns/{0}/reactivate")]
  [InlineData("GET", "/api/campaigns/{0}/entries")]
  [InlineData("POST", "/api/campaigns/{0}/entries")]
  [InlineData("PATCH", "/api/campaigns/{0}/entries/{0}")]
  [InlineData("DELETE", "/api/campaigns/{0}/entries/{0}")]
  [InlineData("POST", "/api/campaigns/{0}/entries/{0}/notes")]
  [InlineData("PATCH", "/api/campaigns/{0}/notes/{0}")]
  [InlineData("DELETE", "/api/campaigns/{0}/notes/{0}")]
  [InlineData("GET", "/api/campaigns/{0}/private-notes")]
  [InlineData("POST", "/api/campaigns/{0}/private-notes")]
  [InlineData("PATCH", "/api/campaigns/{0}/private-notes/{0}")]
  [InlineData("DELETE", "/api/campaigns/{0}/private-notes/{0}")]
  [InlineData("GET", "/api/campaigns/{0}/invites")]
  [InlineData("POST", "/api/campaigns/{0}/invites")]
  [InlineData("DELETE", "/api/campaigns/{0}/invites/{0}")]
  [InlineData("GET", "/api/invites/sometoken")]
  [InlineData("POST", "/api/invites/sometoken/accept")]
  [InlineData("GET", "/api/campaigns/{0}/members")]
  [InlineData("DELETE", "/api/campaigns/{0}/members/me")]
  [InlineData("DELETE", "/api/campaigns/{0}/members/{0}")]
  [InlineData("POST", "/api/campaigns/{0}/characters/{0}")]
  [InlineData("DELETE", "/api/campaigns/{0}/characters/{0}")]
  [InlineData("POST", "/api/campaigns/{0}/handover")]
  [InlineData("DELETE", "/api/campaigns/{0}/handover")]
  [InlineData("POST", "/api/campaigns/{0}/handover/accept")]
  [InlineData("POST", "/api/campaigns/{0}/handover/decline")]
  [InlineData("GET", "/api/characters/{0}/campaigns")]
  [InlineData("DELETE", "/api/users/me")]
  public async Task EveryRouteRequiresASignedInUser(string method, string route)
  {
    ApiClient anonymous = new(factory.CreateClient());

    HttpStatusCode status = await anonymous.StatusAsync(new HttpMethod(method), string.Format(route, Id), new { });

    Assert.Equal(HttpStatusCode.Unauthorized, status);
  }

  [Fact]
  public async Task CreateStartArchiveReactivateAndList()
  {
    ApiClient dm = await factory.UserAsync("dm");

    CampaignDto draft = await dm.CreateCampaignAsync("Curse", start: false);
    Assert.Equal(CampaignStatusEnum.Draft, draft.Status);
    Assert.Equal(CampaignRoleEnum.Dm, draft.Role);
    CampaignDto active = await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/start")).ReadAsync<CampaignDto>();
    Assert.Equal(CampaignStatusEnum.Active, active.Status);
    CampaignDto archived = await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/archive")).ReadAsync<CampaignDto>();
    Assert.Equal(CampaignStatusEnum.Archived, archived.Status);
    CampaignDto again = await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/reactivate")).ReadAsync<CampaignDto>();
    Assert.Equal(CampaignStatusEnum.Active, again.Status);

    IReadOnlyList<CampaignSummaryDto> list = await dm.ListAsync<CampaignSummaryDto>("/api/campaigns");
    Assert.Equal("Curse", Assert.Single(list).Name);
  }

  [Fact]
  public async Task WrongTransitionsAndBlankNamesAre422()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto draft = await dm.CreateCampaignAsync(start: false);

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/archive"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/reactivate"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, "/api/campaigns", new CreateCampaignDto("  ")));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{draft.Id}", new UpdateCampaignDto("")));
  }

  [Fact]
  public async Task OnlyTheDmChangesTheCampaign()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);

    CampaignDto changed = await (await dm.SendAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}", new UpdateCampaignDto("Renamed"))).ReadAsync<CampaignDto>();

    Assert.Equal("Renamed", changed.Name);
    Assert.Equal(CampaignRoleEnum.Player, (await player.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Role);
    foreach (string route in new[] { "start", "archive", "reactivate" })
    {
      Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/{route}"));
    }

    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}", new UpdateCampaignDto("Mine")));
    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
  }

  [Fact]
  public async Task AStrangerGetsTheSame404AsForAnUnknownCampaign()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient stranger = await factory.UserAsync("stranger");
    CampaignDto campaign = await dm.CreateCampaignAsync();

    using HttpResponseMessage hidden = await stranger.SendAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}");
    using HttpResponseMessage missing = await stranger.SendAsync(HttpMethod.Get, $"/api/campaigns/{Guid.NewGuid()}");

    Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    Assert.Equal(await Detail(missing), await Detail(hidden));
    Assert.Empty(await stranger.ListAsync<CampaignSummaryDto>("/api/campaigns"));
    foreach (string route in new[] { "entries", "members", "private-notes", "invites" })
    {
      Assert.Equal(HttpStatusCode.NotFound, await stranger.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}/{route}"));
    }

    Assert.Equal(HttpStatusCode.NotFound, await stranger.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}", new UpdateCampaignDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await stranger.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
  }

  [Fact]
  public async Task ArchivedCampaignIsReadOnlyAndOnlyAnArchivedOneCanBeDeleted()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await dm.AddEntryAsync(campaign.Id, "Day one");

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/archive");

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/entries", new CreateStoryEntryDto("Late")));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}", new UpdateCampaignDto("Late")));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/invites", new CreateInviteDto()));
    Assert.Single(await dm.ListAsync<StoryEntryDto>($"/api/campaigns/{campaign.Id}/entries"));

    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}"));
    Assert.Empty(await dm.ListAsync<CampaignSummaryDto>("/api/campaigns"));
  }

  private static async Task<string?> Detail(HttpResponseMessage response)
  {
    using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    return document.RootElement.GetProperty("detail").GetString();
  }
}
