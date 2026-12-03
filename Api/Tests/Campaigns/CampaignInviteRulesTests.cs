using System.Net;
using System.Net.Http.Headers;
using System.Text;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Invite lifetime, seats and malformed requests
/// </summary>
public sealed class CampaignInviteRulesTests(ApiFactory factory): IClassFixture<ApiFactory>
{
  [Theory]
  [InlineData(0)]
  [InlineData(2)]
  [InlineData(365)]
  public async Task InvalidDaysAre422(int days)
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/invites", new CreateInviteDto(days)));
  }

  [Fact]
  public async Task NoBodyMeansSevenDays()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();

    CreatedInviteDto created = await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/invites")).ReadAsync<CreatedInviteDto>();

    Assert.Equal(7, Math.Round((created.Invite.ExpiresAt - created.Invite.CreatedAt).TotalDays));
  }

  [Theory]
  [InlineData("POST", "/api/campaigns", "{ not json")]
  [InlineData("PATCH", "/api/campaigns/{id}", "{ not json")]
  [InlineData("POST", "/api/campaigns/{id}/entries", "{\"title\":\"x\",\"date\":\"not a date\"}")]
  [InlineData("POST", "/api/campaigns/{id}/handover", "{\"toUserId\":\"not a guid\"}")]
  [InlineData("POST", "/api/invites/sometoken/accept", "{\"characterId\":\"not a guid\"}")]
  public async Task MalformedBodiesAre400(string method, string route, string body)
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    HttpRequestMessage request = new(new HttpMethod(method), route.Replace("{id}", campaign.Id.ToString()))
    {
      Content = new StringContent(body, Encoding.UTF8, new MediaTypeHeaderValue("application/json")),
    };

    using HttpResponseMessage response = await dm.Http.SendAsync(request);

    Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
  }

  [Fact]
  public async Task TheNinthPlayerIsRefusedAndTheInviteStaysOpen()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    for (int index = 0; index < 7; index++)
    {
      await (await factory.UserAsync($"p{index}")).JoinAsync(dm, campaign.Id);
    }

    CreatedInviteDto spare = await dm.InviteAsync(campaign.Id);

    // one seat is left and held by the spare invite; the eighth player takes it, the ninth finds the campaign full
    ApiClient eighth = await factory.UserAsync("eighth");
    await eighth.SendAsync(HttpMethod.Post, $"/api/invites/{spare.TokenOf()}/accept");
    ApiClient ninth = await factory.UserAsync("ninth");
    string late = await InsertOpenInviteAsync(dm, campaign.Id);

    using HttpResponseMessage full = await ninth.SendAsync(HttpMethod.Post, $"/api/invites/{late}/accept");

    Assert.Equal(HttpStatusCode.UnprocessableEntity, full.StatusCode);
    Assert.Contains("full", await full.Content.ReadAsStringAsync());
  }

  [Fact]
  public async Task OpenInvitesCountAsSeats()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    for (int index = 0; index < 8; index++)
    {
      await dm.InviteAsync(campaign.Id);
    }

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/invites", new CreateInviteDto(7)));
  }

  [Fact]
  public async Task AnExpiredInviteCannotBeAccepted()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CreatedInviteDto created = await dm.InviteAsync(campaign.Id, 1);
    await factory.ExpireInviteAsync(created.Invite.Id);

    Assert.Equal(InviteStatusEnum.Expired, (await player.GetAsync<InvitePreviewDto>($"/api/invites/{created.TokenOf()}")).Status);
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{created.TokenOf()}/accept"));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}"));
  }

  /// <summary>
  ///   The 8 seats are full of members after the eighth joined, so a further invite can only come from the database
  /// </summary>
  private async Task<string> InsertOpenInviteAsync(ApiClient dm, Guid campaignId)
  {
    string token = Guid.NewGuid().ToString("N");
    await factory.InsertInviteAsync(campaignId, await dm.UserIdAsync(), token);
    return token;
  }
}
