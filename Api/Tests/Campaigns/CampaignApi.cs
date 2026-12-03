using System.Net;
using System.Net.Http.Json;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Common.Enum.Campaign;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Calls of the campaign routes for the tests; answers are returned as they are, so tests can check status codes and the
///   raw JSON for fields that must not be there
/// </summary>
public static class CampaignApi
{
  public static async Task<ApiClient> UserAsync(this ApiFactory factory, string name)
  {
    ApiClient api = new(factory.CreateClient());
    await api.SignInAsync($"{name}-{Guid.NewGuid():N}");
    return api;
  }

  public static Task<HttpResponseMessage> SendAsync(this ApiClient api, HttpMethod method, string url, object? body = null)
  {
    HttpRequestMessage request = new(method, url);
    if (body != null)
    {
      request.Content = JsonContent.Create(body, options: ApiClient.Json);
    }

    return api.Http.SendAsync(request);
  }

  public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
  {
    Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    return (await response.Content.ReadFromJsonAsync<T>(ApiClient.Json))!;
  }

  public static async Task<HttpStatusCode> StatusAsync(this ApiClient api, HttpMethod method, string url, object? body = null)
  {
    using HttpResponseMessage response = await api.SendAsync(method, url, body);
    return response.StatusCode;
  }

  public static async Task<string> RawAsync(this ApiClient api, string url)
  {
    using HttpResponseMessage response = await api.SendAsync(HttpMethod.Get, url);
    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    return await response.Content.ReadAsStringAsync();
  }

  public static async Task<CampaignDto> CreateCampaignAsync(this ApiClient dm, string name = "Lost Mine", bool start = true)
  {
    CampaignDto campaign = await (await dm.SendAsync(HttpMethod.Post, "/api/campaigns", new CreateCampaignDto(name, "A start"))).ReadAsync<CampaignDto>();
    return start
      ? await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/start")).ReadAsync<CampaignDto>()
      : campaign;
  }

  public static async Task<CreatedInviteDto> InviteAsync(this ApiClient dm, Guid campaignId, int days = 7)
    => await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaignId}/invites", new CreateInviteDto(days))).ReadAsync<CreatedInviteDto>();

  public static string TokenOf(this CreatedInviteDto invite) => invite.Path["/invite/".Length..];

  public static async Task<CampaignDto> JoinAsync(this ApiClient player, ApiClient dm, Guid campaignId, Guid? characterId = null)
  {
    CreatedInviteDto invite = await dm.InviteAsync(campaignId);
    return await (await player.SendAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new AcceptInviteDto(characterId))).ReadAsync<CampaignDto>();
  }

  public static async Task<Guid> UserIdAsync(this ApiClient api)
    => (await api.GetAsync<CurrentUserDto>("/api/users/me")).Id;

  public static async Task<StoryEntryDto> AddEntryAsync(this ApiClient dm, Guid campaignId, string title, bool dmOnly = false)
    => await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaignId}/entries", new CreateStoryEntryDto(title, "text of " + title, null, dmOnly))).ReadAsync<StoryEntryDto>();

  public static Task<IReadOnlyList<T>> ListAsync<T>(this ApiClient api, string url) => api.GetAsync<IReadOnlyList<T>>(url);
}
