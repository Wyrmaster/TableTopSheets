using System.Net;
using System.Text.Json;
using TableTopSheets.Api.Contracts;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Tester: every campaign route as stranger, player, removed player and old DM; ids of campaign A used under campaign B
/// </summary>
public sealed class TesterAccessMatrixTests(ApiFactory factory): IClassFixture<ApiFactory>
{
  private static readonly (string Method, string Route, object? Body, bool DmOnly)[] Routes =
  [
    ("GET", "/api/campaigns/{c}", null, false),
    ("PATCH", "/api/campaigns/{c}", new UpdateCampaignDto("x"), true),
    ("POST", "/api/campaigns/{c}/start", null, true),
    ("POST", "/api/campaigns/{c}/archive", null, true),
    ("POST", "/api/campaigns/{c}/reactivate", null, true),
    ("GET", "/api/campaigns/{c}/entries", null, false),
    ("POST", "/api/campaigns/{c}/entries", new CreateStoryEntryDto("t"), true),
    ("PATCH", "/api/campaigns/{c}/entries/{e}", new UpdateStoryEntryDto("t"), true),
    ("DELETE", "/api/campaigns/{c}/entries/{e}", null, true),
    ("GET", "/api/campaigns/{c}/private-notes", null, false),
    ("POST", "/api/campaigns/{c}/private-notes", new NoteTextDto("n"), false),
    ("GET", "/api/campaigns/{c}/invites", null, true),
    ("POST", "/api/campaigns/{c}/invites", new CreateInviteDto(7), true),
    ("GET", "/api/campaigns/{c}/members", null, false),
    ("DELETE", "/api/campaigns/{c}/members/{u}", null, true),
    ("DELETE", "/api/campaigns/{c}/members/me", null, false),
    ("POST", "/api/campaigns/{c}/handover", null, true),
    ("DELETE", "/api/campaigns/{c}/handover", null, true),
    ("DELETE", "/api/campaigns/{c}", null, true),
  ];

  private static string Fill(string route, Guid campaign, Guid entry, Guid user)
    => route.Replace("{c}", campaign.ToString()).Replace("{e}", entry.ToString()).Replace("{u}", user.ToString());

  [Fact]
  public async Task StrangerAndRemovedPlayerGetTheSame404EverywhereAndNeverMutate()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient stranger = await factory.UserAsync("stranger");
    ApiClient removed = await factory.UserAsync("removed");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(campaign.Id, "secret entry", true);
    await removed.JoinAsync(dm, campaign.Id);
    await dm.SendAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/{await removed.UserIdAsync()}");
    Guid dmId = await dm.UserIdAsync();

    List<string> problems = [];
    string? missingBody = null;
    foreach ((string method, string route, object? body, _) in Routes)
    {
      foreach ((string who, ApiClient api) in new[] { ("stranger", stranger), ("removed", removed) })
      {
        using HttpResponseMessage response = await api.SendAsync(new HttpMethod(method), Fill(route, campaign.Id, entry.Id, dmId), body ?? (method is "POST" or "PATCH" ? new { } : null));
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
          problems.Add($"{who} {method} {route} -> {(int)response.StatusCode}");
        }
      }

      using HttpResponseMessage unknown = await stranger.SendAsync(new HttpMethod(method), Fill(route, Guid.NewGuid(), entry.Id, dmId), body ?? (method is "POST" or "PATCH" ? new { } : null));
      string text = await unknown.Content.ReadAsStringAsync();
      using HttpResponseMessage real = await stranger.SendAsync(new HttpMethod(method), Fill(route, campaign.Id, entry.Id, dmId), body ?? (method is "POST" or "PATCH" ? new { } : null));
      string realText = await real.Content.ReadAsStringAsync();
      if (Strip(text) != Strip(realText))
      {
        problems.Add($"{method} {route}: body differs for unknown vs foreign campaign: '{Strip(text)}' vs '{Strip(realText)}'");
      }

      missingBody = text;
    }

    Assert.True(problems.Count == 0, string.Join("\n", problems));
    Assert.NotNull(missingBody);
    // nothing changed
    Assert.Equal("Lost Mine", (await dm.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Name);
  }

  private static string Strip(string json)
  {
    using JsonDocument document = JsonDocument.Parse(json);
    return string.Join("|", document.RootElement.EnumerateObject().Where(p => p.Name is not ("traceId" or "instance")).Select(p => $"{p.Name}={p.Value}"));
  }

  [Fact]
  public async Task PlayerGets403OnEveryDmRouteAndOldDmAfterHandoverToo()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(campaign.Id, "e");
    await player.JoinAsync(dm, campaign.Id);
    Guid dmId = await dm.UserIdAsync();

    List<string> problems = [];
    foreach ((string method, string route, object? body, bool dmOnly) in Routes.Where(r => r.DmOnly))
    {
      HttpStatusCode status = await player.StatusAsync(new HttpMethod(method), Fill(route, campaign.Id, entry.Id, dmId), body ?? (method is "POST" ? new { } : null));
      if (status != HttpStatusCode.Forbidden)
      {
        problems.Add($"player {method} {route} -> {(int)status}");
      }
    }

    Assert.True(problems.Count == 0, string.Join("\n", problems));

    // handover, then the old DM is a player
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await player.UserIdAsync()));
    await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept");
    foreach ((string method, string route, object? body, bool dmOnly) in Routes.Where(r => r.DmOnly))
    {
      HttpStatusCode status = await dm.StatusAsync(new HttpMethod(method), Fill(route, campaign.Id, entry.Id, dmId), body ?? (method is "POST" ? new { } : null));
      if (status != HttpStatusCode.Forbidden)
      {
        problems.Add($"old dm {method} {route} -> {(int)status}");
      }
    }

    Assert.True(problems.Count == 0, string.Join("\n", problems));
  }

  [Fact]
  public async Task IdsOfCampaignAUnderCampaignBReachNothing()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto a = await dm.CreateCampaignAsync("A");
    CampaignDto b = await dm.CreateCampaignAsync("B");
    await player.JoinAsync(dm, a.Id);
    await player.JoinAsync(dm, b.Id);
    StoryEntryDto entryA = await dm.AddEntryAsync(a.Id, "entry A");
    StoryEntryDto dmOnlyA = await dm.AddEntryAsync(a.Id, "dm only A", true);
    EntryNoteDto noteA = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{a.Id}/entries/{entryA.Id}/notes", new NoteTextDto("note a"))).ReadAsync<EntryNoteDto>();
    EntryNoteDto dmNoteA = await (await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{a.Id}/entries/{dmOnlyA.Id}/notes", new NoteTextDto("dm note"))).ReadAsync<EntryNoteDto>();
    PrivateNoteDto privateA = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{a.Id}/private-notes", new NoteTextDto("priv a"))).ReadAsync<PrivateNoteDto>();
    CreatedInviteDto inviteA = await dm.InviteAsync(a.Id);

    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{b.Id}/entries/{entryA.Id}", new UpdateStoryEntryDto("hacked")));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{b.Id}/entries/{entryA.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{b.Id}/entries/{entryA.Id}/notes", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{b.Id}/entries/{entryA.Id}/notes", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{b.Id}/notes/{noteA.Id}", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{b.Id}/notes/{noteA.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{b.Id}/notes/{noteA.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{b.Id}/private-notes/{privateA.Id}", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{b.Id}/private-notes/{privateA.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{b.Id}/invites/{inviteA.Invite.Id}"));

    // a player addressing a DM-only entry or its note answers like an unknown one
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{a.Id}/entries/{dmOnlyA.Id}/notes", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{a.Id}/notes/{dmNoteA.Id}", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{a.Id}/notes/{dmNoteA.Id}"));
    // the DM cannot touch the private note of a player
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{a.Id}/private-notes/{privateA.Id}", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{a.Id}/private-notes/{privateA.Id}"));
    // the DM does not edit a player's note, but may delete it
    Assert.Equal(HttpStatusCode.Forbidden, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{a.Id}/notes/{noteA.Id}", new NoteTextDto("x")));

    Assert.Equal("note a", (await dm.ListAsync<StoryEntryDto>($"/api/campaigns/{a.Id}/entries")).Single(e => e.Id == entryA.Id).Notes.Single().Text);
    Assert.Equal("priv a", (await player.ListAsync<PrivateNoteDto>($"/api/campaigns/{a.Id}/private-notes")).Single().Text);
  }

  [Fact]
  public async Task OtherUsersIdsInAttachRemoveAndHandover()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient p1 = await factory.UserAsync("p1");
    ApiClient p2 = await factory.UserAsync("p2");
    ApiClient outsider = await factory.UserAsync("outsider");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await p1.JoinAsync(dm, campaign.Id);
    await p2.JoinAsync(dm, campaign.Id);
    CharacterStateDto c1 = await p1.CreateDraftAsync("c1");
    CharacterStateDto cOut = await outsider.CreateDraftAsync("cout");

    Assert.Equal(HttpStatusCode.NotFound, await p2.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{c1.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{c1.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await p1.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{cOut.Id}"));
    await p1.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{c1.Id}");
    // p2 detaches p1's character
    Assert.Equal(HttpStatusCode.NotFound, await p2.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/characters/{c1.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/characters/{c1.Id}"));
    Assert.Single(await dm.ListAsync<CampaignMemberDto>($"/api/campaigns/{campaign.Id}/members"), m => m.Characters.Count == 1);
    // outsider's character via accept
    CreatedInviteDto invite = await dm.InviteAsync(campaign.Id);
    ApiClient joiner = await factory.UserAsync("joiner");
    Assert.Equal(HttpStatusCode.NotFound, await joiner.StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new AcceptInviteDto(cOut.Id)));
    Assert.Equal(HttpStatusCode.NotFound, await joiner.StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new AcceptInviteDto(Guid.NewGuid())));
    // the invite is still open after the refused attach
    Assert.Equal(TableTopSheets.Common.Enum.Campaign.InviteStatusEnum.Open, (await joiner.GetAsync<InvitePreviewDto>($"/api/invites/{invite.TokenOf()}")).Status);

    // remove: stranger userid, self, dm self
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/{await outsider.UserIdAsync()}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/{await dm.UserIdAsync()}"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/me"));
    Assert.Equal(HttpStatusCode.NotFound, await outsider.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/me"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await outsider.UserIdAsync())));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(Guid.NewGuid())));
    // handover to p1, p2 cannot answer, outsider cannot answer
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await p1.UserIdAsync()));
    Assert.Equal(HttpStatusCode.Forbidden, await p2.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept"));
    Assert.Equal(HttpStatusCode.Forbidden, await p2.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/decline"));
    Assert.Equal(HttpStatusCode.NotFound, await outsider.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept"));
    // p2 must not see the proposal
    Assert.Null((await p2.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Handover);
    Assert.False((await p2.ListAsync<CampaignSummaryDto>("/api/campaigns")).Single().HandoverOffered);
    // proposed player leaves => proposal gone
    await p1.SendAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/me");
    Assert.Null((await dm.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Handover);
    Assert.Equal(HttpStatusCode.NotFound, await p1.StatusAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept"));
  }
}
