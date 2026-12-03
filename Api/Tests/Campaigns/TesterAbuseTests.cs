using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence;
using Xunit.Abstractions;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Tester: invite abuse, races, hostile input, state machine and deletions
/// </summary>
public sealed class TesterAbuseTests(ApiFactory factory, ITestOutputHelper output): IClassFixture<ApiFactory>
{
  private async Task<int> PlayersAsync(Guid campaignId)
  {
    using IServiceScope scope = factory.Services.CreateScope();
    return await scope.ServiceProvider.GetRequiredService<TableTopSheetsContext>().CampaignMembers.CountAsync(m => m.CampaignId == campaignId);
  }

  [Theory]
  [InlineData("")]
  [InlineData("%20")]
  [InlineData("..%2f..%2fapi%2fcampaigns")]
    [InlineData("' OR 1=1 --")]
  [InlineData("日本語😀")]
  [InlineData("a.b")]
  public async Task WeirdTokensAre404Or400Never500(string token)
  {
    ApiClient user = await factory.UserAsync("u");
    foreach ((HttpMethod method, string suffix) in new[] { (HttpMethod.Get, ""), (HttpMethod.Post, "/accept") })
    {
      HttpStatusCode status = await user.StatusAsync(method, $"/api/invites/{token}{suffix}", method == HttpMethod.Post ? new { } : null);
      output.WriteLine($"{method} '{token}{suffix}' -> {(int)status}");
      Assert.True((int)status < 500, $"{method} {token} -> {(int)status}");
    }
  }

  [Fact]
  public async Task VeryLongTokenIsNot500()
  {
    ApiClient user = await factory.UserAsync("u");
    HttpStatusCode status = await user.StatusAsync(HttpMethod.Get, "/api/invites/" + new string('a', 200_000));
    output.WriteLine($"200k token -> {(int)status}");
    Assert.True((int)status < 500);
  }

  [Fact]
  public async Task InviteBoundariesReuseRevokedAndTwoInvitesForOneUser()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CreatedInviteDto one = await dm.InviteAsync(campaign.Id);
    CreatedInviteDto two = await dm.InviteAsync(campaign.Id);
    CreatedInviteDto three = await dm.InviteAsync(campaign.Id);

    // revoked
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/invites/{three.Invite.Id}"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/invites/{three.Invite.Id}"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{three.TokenOf()}/accept", new { }));
    // accept one, second invite for same user is refused and stays open
    Assert.Equal(HttpStatusCode.OK, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{one.TokenOf()}/accept", new { }));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{two.TokenOf()}/accept", new { }));
    Assert.Equal(InviteStatusEnum.Open, (await player.GetAsync<InvitePreviewDto>($"/api/invites/{two.TokenOf()}")).Status);
    // the used invite cannot be revoked
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/invites/{one.Invite.Id}"));
    // the DM accepting an own invite
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/invites/{two.TokenOf()}/accept", new { }));
    // expiry boundary by DB
    await factory.ExpireInviteAsync(two.Invite.Id);
    ApiClient late = await factory.UserAsync("late");
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await late.StatusAsync(HttpMethod.Post, $"/api/invites/{two.TokenOf()}/accept", new { }));
    Assert.Equal(InviteStatusEnum.Expired, (await late.GetAsync<InvitePreviewDto>($"/api/invites/{two.TokenOf()}")).Status);
  }

  [Fact]
  public async Task DraftAndArchivedCampaignsRefuseInvitesAndAccepts()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto draft = await dm.CreateCampaignAsync("d", false);
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/invites", new CreateInviteDto(7)));
    CampaignDto active = await dm.CreateCampaignAsync("a");
    CreatedInviteDto invite = await dm.InviteAsync(active.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{active.Id}/archive");
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new { }));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{active.Id}/invites", new CreateInviteDto(7)));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{active.Id}/reactivate");
    // revoked invites do not come back
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new { }));
    // archive, list shows revoked
    Assert.All(await dm.ListAsync<InviteDto>($"/api/campaigns/{active.Id}/invites"), i => Assert.Equal(InviteStatusEnum.Revoked, i.Status));
  }

  [Fact]
  public async Task ParallelAcceptsOfOneInviteHaveOneWinner()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CreatedInviteDto invite = await dm.InviteAsync(campaign.Id);
    List<ApiClient> users = [];
    for (int i = 0; i < 10; i++)
    {
      users.Add(await factory.UserAsync("racer"));
    }

    HttpStatusCode[] results = await Task.WhenAll(users.Select(u => u.StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new { })));
    output.WriteLine(string.Join(",", results.Select(r => (int)r)));
    Assert.Equal(1, results.Count(r => r == HttpStatusCode.OK));
    Assert.DoesNotContain(results, r => (int)r >= 500);
    Assert.Equal(1, await PlayersAsync(campaign.Id));
  }

  [Fact]
  public async Task ParallelAcceptsOfMoreInvitesThanSeatsNeverExceedEightPlayers()
  {
    for (int round = 0; round < 8; round++)
    {
      ApiClient dm = await factory.UserAsync("dm");
      CampaignDto campaign = await dm.CreateCampaignAsync();

      // more open invites than seats: they can only exist because the campaign was empty when they were made
      List<CreatedInviteDto> invites = [];
      for (int i = 0; i < InviteService.MaxPlayers; i++)
      {
        invites.Add(await dm.InviteAsync(campaign.Id));
      }

      for (int i = 0; i < InviteService.MaxPlayers - 1; i++)
      {
        await factory.AddPlayerAsync(campaign.Id, await (await factory.UserAsync("p")).UserIdAsync());
      }

      List<ApiClient> joiners = [];
      foreach (CreatedInviteDto _ in invites)
      {
        joiners.Add(await factory.UserAsync("j"));
      }

      HttpStatusCode[] results = await Task.WhenAll(
        invites.Select((invite, index) => joiners[index].StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new { })));
      int players = await PlayersAsync(campaign.Id);
      output.WriteLine($"round {round}: accept results {string.Join(",", results.Select(r => (int)r))}, players {players}");

      Assert.DoesNotContain(results, r => (int)r >= 500);
      Assert.True(players <= InviteService.MaxPlayers, $"{players} players in round {round}");
      Assert.Equal(1, results.Count(r => r == HttpStatusCode.OK));
    }
  }

  [Fact]
  public async Task OneUserAcceptingTwoInvitesAtOnceJoinsOnce()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("p");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CreatedInviteDto a = await dm.InviteAsync(campaign.Id);
    CreatedInviteDto b = await dm.InviteAsync(campaign.Id);
    HttpStatusCode[] results = await Task.WhenAll(player.StatusAsync(HttpMethod.Post, $"/api/invites/{a.TokenOf()}/accept", new { }), player.StatusAsync(HttpMethod.Post, $"/api/invites/{b.TokenOf()}/accept", new { }));
    output.WriteLine(string.Join(",", results.Select(r => (int)r)));
    Assert.DoesNotContain(results, r => (int)r >= 500);
    Assert.Equal(1, await PlayersAsync(campaign.Id));
  }

  [Fact]
  public async Task HostileInputIsStoredAsPlainTextAndNever500()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    string url = $"/api/campaigns/{campaign.Id}/entries";
    string[] texts = ["<script>alert(1)</script>", "'; DROP TABLE Campaigns; --", "😀 \u0000 ‮ rtl", "line1\r\nline2\n\n  line3  ", new string('x', 5_000_000)];
    foreach (string text in texts)
    {
      HttpResponseMessage response = await dm.SendAsync(HttpMethod.Post, url, new CreateStoryEntryDto("t", text));
      output.WriteLine($"len {text.Length} -> {(int)response.StatusCode}");
      Assert.True((int)response.StatusCode < 500, await response.Content.ReadAsStringAsync());
    }

    List<StoryEntryDto> entries = (await dm.ListAsync<StoryEntryDto>(url)).ToList();
    Assert.Contains(entries, e => e.Text == "<script>alert(1)</script>");
    Assert.Contains(entries, e => e.Text == "line1\r\nline2\n\n  line3  ");
    string raw = await dm.RawAsync(url);
    Assert.Contains("script", raw);

    // title / name variants
    foreach (string bad in (string[])["", " ", "\t\n", null!])
    {
      Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, url, new { title = bad }));
      Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, "/api/campaigns", new { name = bad }));
    }

    // no body, wrong content type, invalid enum/date/guid
    HttpResponseMessage noBody = await dm.Http.PostAsync(url, null);
    output.WriteLine($"no body -> {(int)noBody.StatusCode}");
    Assert.True((int)noBody.StatusCode is >= 400 and < 500);
    HttpResponseMessage plain = await dm.Http.PostAsync(url, new StringContent("title=x", Encoding.UTF8, "text/plain"));
    Assert.True((int)plain.StatusCode is >= 400 and < 500, plain.StatusCode.ToString());
    HttpResponseMessage badDate = await dm.Http.PostAsync(url, new StringContent("{\"title\":\"x\",\"date\":\"2026-13-45\"}", Encoding.UTF8, "application/json"));
    Assert.Equal(HttpStatusCode.BadRequest, badDate.StatusCode);
    HttpResponseMessage badBool = await dm.Http.PostAsync(url, new StringContent("{\"title\":\"x\",\"dmOnly\":\"maybe\"}", Encoding.UTF8, "application/json"));
    Assert.Equal(HttpStatusCode.BadRequest, badBool.StatusCode);
    HttpResponseMessage badGuid = await dm.Http.PostAsync($"/api/campaigns/{campaign.Id}/handover", new StringContent("{\"toUserId\":\"nope\"}", Encoding.UTF8, "application/json"));
    Assert.Equal(HttpStatusCode.BadRequest, badGuid.StatusCode);
    HttpResponseMessage badRoute = await dm.Http.GetAsync("/api/campaigns/not-a-guid");
    output.WriteLine($"bad route guid -> {(int)badRoute.StatusCode}");
    Assert.True((int)badRoute.StatusCode < 500);
    HttpResponseMessage nullBody = await dm.Http.PostAsync("/api/campaigns", new StringContent("null", Encoding.UTF8, "application/json"));
    output.WriteLine($"null body create -> {(int)nullBody.StatusCode}");
    Assert.True((int)nullBody.StatusCode is >= 400 and < 500);
    HttpResponseMessage nullNote = await dm.Http.PostAsync($"/api/campaigns/{campaign.Id}/private-notes", new StringContent("null", Encoding.UTF8, "application/json"));
    output.WriteLine($"null body private note -> {(int)nullNote.StatusCode}");
    Assert.True((int)nullNote.StatusCode is >= 400 and < 500);
    HttpResponseMessage nullHandover = await dm.Http.PostAsync($"/api/campaigns/{campaign.Id}/handover", new StringContent("null", Encoding.UTF8, "application/json"));
    Assert.True((int)nullHandover.StatusCode is >= 400 and < 500);
  }

  [Fact]
  public async Task UpdateWithNullFieldsAndWhitespaceKeepsData()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(campaign.Id, "keep");
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}/entries/{entry.Id}", new { title = "  " }));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}", new { name = "  " }));
    Assert.Equal(HttpStatusCode.OK, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{campaign.Id}", new { }));
    Assert.Equal("keep", (await dm.ListAsync<StoryEntryDto>($"/api/campaigns/{campaign.Id}/entries")).Single().Title);
  }

  [Fact]
  public async Task ArchivedRefusesEveryWriteRoute()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(campaign.Id, "e");
    await player.JoinAsync(dm, campaign.Id);
    CharacterStateDto character = await player.CreateDraftAsync();
    EntryNoteDto note = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/entries/{entry.Id}/notes", new NoteTextDto("n"))).ReadAsync<EntryNoteDto>();
    PrivateNoteDto priv = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/private-notes", new NoteTextDto("p"))).ReadAsync<PrivateNoteDto>();
    CreatedInviteDto invite = await dm.InviteAsync(campaign.Id);
    ApiClient other = await factory.UserAsync("other");
    await other.JoinAsync(dm, campaign.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await player.UserIdAsync()));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/archive");
    string c = $"/api/campaigns/{campaign.Id}";
    Guid pid = await player.UserIdAsync();

    (ApiClient who, HttpMethod method, string route, object? body)[] writes =
    [
      (dm, HttpMethod.Patch, c, new { name = "x" }),
      (dm, HttpMethod.Post, c + "/entries", new { title = "x" }),
      (dm, HttpMethod.Patch, $"{c}/entries/{entry.Id}", new { title = "x" }),
      (dm, HttpMethod.Delete, $"{c}/entries/{entry.Id}", null),
      (player, HttpMethod.Post, $"{c}/entries/{entry.Id}/notes", new { text = "x" }),
      (player, HttpMethod.Patch, $"{c}/notes/{note.Id}", new { text = "x" }),
      (player, HttpMethod.Delete, $"{c}/notes/{note.Id}", null),
      (dm, HttpMethod.Delete, $"{c}/notes/{note.Id}", null),
      (player, HttpMethod.Post, c + "/private-notes", new { text = "x" }),
      (player, HttpMethod.Patch, $"{c}/private-notes/{priv.Id}", new { text = "x" }),
      (player, HttpMethod.Delete, $"{c}/private-notes/{priv.Id}", null),
      (dm, HttpMethod.Post, c + "/invites", new { days = 7 }),
      (dm, HttpMethod.Delete, $"{c}/invites/{invite.Invite.Id}", null),
      (dm, HttpMethod.Delete, $"{c}/members/{pid}", null),
      (player, HttpMethod.Delete, c + "/members/me", null),
      (player, HttpMethod.Post, $"{c}/characters/{character.Id}", null),
      (player, HttpMethod.Delete, $"{c}/characters/{character.Id}", null),
      (dm, HttpMethod.Post, c + "/handover", new { toUserId = pid }),
      (player, HttpMethod.Post, c + "/handover/accept", null),
      (dm, HttpMethod.Post, c + "/start", null),
      (dm, HttpMethod.Post, c + "/archive", null),
    ];
    List<string> problems = [];
    foreach ((ApiClient who, HttpMethod method, string route, object? body) in writes)
    {
      HttpStatusCode status = await who.StatusAsync(method, route, body);
      if (status is HttpStatusCode.OK or HttpStatusCode.NoContent or HttpStatusCode.Created)
      {
        problems.Add($"{method} {route} -> {(int)status} while archived");
      }
      else if (status != HttpStatusCode.UnprocessableEntity)
      {
        output.WriteLine($"{method} {route} -> {(int)status}");
      }
    }

    // withdraw / decline while archived: proposal was removed on archive
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, c + "/handover"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, c + "/handover/decline"));
    Assert.True(problems.Count == 0, string.Join("\n", problems));
    // reads still work
    Assert.Single(await player.ListAsync<PrivateNoteDto>($"{c}/private-notes"));
    Assert.Equal(HttpStatusCode.OK, await player.StatusAsync(HttpMethod.Get, c + "/members"));
  }

  [Fact]
  public async Task DeleteCascadeLeavesCharactersAndInviteAndProposalStopWorking()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    ApiClient other = await factory.UserAsync("other");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto character = await player.CreateDraftAsync();
    CharacterStateDto dmCharacter = await dm.CreateDraftAsync("dmchar");
    await player.JoinAsync(dm, campaign.Id, character.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{dmCharacter.Id}");
    StoryEntryDto entry = await dm.AddEntryAsync(campaign.Id, "e");
    await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/entries/{entry.Id}/notes", new NoteTextDto("n"));
    await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/private-notes", new NoteTextDto("p"));
    CreatedInviteDto invite = await dm.InviteAsync(campaign.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await player.UserIdAsync()));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/archive");

    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, $"/api/invites/{invite.TokenOf()}/accept", new { }));
    Assert.Empty(await player.ListAsync<CampaignSummaryDto>("/api/campaigns"));
    Assert.Equal(character.Id, (await player.GetAsync<CharacterStateDto>($"/api/characters/{character.Id}")).Id);
    Assert.Equal(dmCharacter.Id, (await dm.GetAsync<CharacterStateDto>($"/api/characters/{dmCharacter.Id}")).Id);
    Assert.Empty(await player.ListAsync<CharacterCampaignDto>($"/api/characters/{character.Id}/campaigns"));
  }

  [Fact]
  public async Task DeleteMustNotWorkInDraftOrActive()
  {
    ApiClient dm = await factory.UserAsync("dm");
    CampaignDto draft = await dm.CreateCampaignAsync("d", false);
    CampaignDto active = await dm.CreateCampaignAsync("a");
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{draft.Id}"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{active.Id}"));
    foreach (string t in (string[])["reactivate", "archive"])
    {
      Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{draft.Id}/{t}"));
    }

    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{active.Id}/start"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{active.Id}/reactivate"));
  }

  [Fact]
  public async Task HandoverStates()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient p1 = await factory.UserAsync("p1");
    ApiClient p2 = await factory.UserAsync("p2");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await p1.JoinAsync(dm, campaign.Id);
    await p2.JoinAsync(dm, campaign.Id);
    string h = $"/api/campaigns/{campaign.Id}/handover";
    Guid id1 = await p1.UserIdAsync();
    Guid id2 = await p2.UserIdAsync();
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Post, h, new ProposeHandoverDto(id1)));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, h, new ProposeHandoverDto(id2)));
    // race accept vs withdraw
    HttpStatusCode[] race = await Task.WhenAll(p1.StatusAsync(HttpMethod.Post, h + "/accept"), dm.StatusAsync(HttpMethod.Delete, h));
    output.WriteLine("accept/withdraw: " + string.Join(",", race.Select(r => (int)r)));
    int raceFailures = race.Count(r => (int)r >= 500);
    List<CampaignMemberDto> members = (await p2.ListAsync<CampaignMemberDto>($"/api/campaigns/{campaign.Id}/members")).ToList();
    Assert.Single(members, m => m.Role == CampaignRoleEnum.Dm);
    Assert.Equal(3, members.Count);
    // double accept
    HttpStatusCode second = await p1.StatusAsync(HttpMethod.Post, h + "/accept");
    Assert.NotEqual(HttpStatusCode.NoContent, second);
    // concurrent double accept
    CampaignDto c2 = await dm.CreateCampaignAsync("c2");
    await p1.JoinAsync(dm, c2.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{c2.Id}/handover", new ProposeHandoverDto(id1));
    HttpStatusCode[] twice = await Task.WhenAll(p1.StatusAsync(HttpMethod.Post, $"/api/campaigns/{c2.Id}/handover/accept"), p1.StatusAsync(HttpMethod.Post, $"/api/campaigns/{c2.Id}/handover/accept"));
    output.WriteLine("double accept: " + string.Join(",", twice.Select(r => (int)r)));
    Assert.DoesNotContain(twice, r => (int)r >= 500);
    List<CampaignMemberDto> m2 = (await p1.ListAsync<CampaignMemberDto>($"/api/campaigns/{c2.Id}/members")).ToList();
    Assert.Single(m2, m => m.Role == CampaignRoleEnum.Dm);
    Assert.Equal(2, m2.Count);
    Assert.True(raceFailures == 0, "accept/withdraw race answered 5xx");
  }

  [Fact]
  public async Task HandoverKeepsOldDmCharacterNotesAndRemovesNothingElse()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto dmChar = await dm.CreateDraftAsync("dmchar");
    CharacterStateDto pChar = await player.CreateDraftAsync("pchar");
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{dmChar.Id}");
    await player.JoinAsync(dm, campaign.Id, pChar.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/private-notes", new NoteTextDto("dm private"));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await player.UserIdAsync()));
    await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept");
    List<CampaignMemberDto> members = (await player.ListAsync<CampaignMemberDto>($"/api/campaigns/{campaign.Id}/members")).ToList();
    Assert.Equal("pchar", members.Single(m => m.Role == CampaignRoleEnum.Dm).Characters.Single().Name);
    Assert.Equal("dmchar", members.Single(m => m.Role == CampaignRoleEnum.Player).Characters.Single().Name);
    Assert.Equal("dm private", (await dm.ListAsync<PrivateNoteDto>($"/api/campaigns/{campaign.Id}/private-notes")).Single().Text);
    // old DM may now leave and then loses private notes
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{campaign.Id}/members/me"));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}/private-notes"));
  }

  [Fact]
  public async Task AccountDeletionVariants()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    ApiClient writer = await factory.UserAsync("writer");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);
    await writer.JoinAsync(dm, campaign.Id);
    StoryEntryDto entry = await dm.AddEntryAsync(campaign.Id, "e");
    await writer.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/entries/{entry.Id}/notes", new NoteTextDto("by writer"));
    CharacterStateDto character = await writer.CreateDraftAsync("w");
    await writer.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/characters/{character.Id}");
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await player.UserIdAsync()));

    // DM with pending proposal blocked
    HttpResponseMessage blocked = await dm.SendAsync(HttpMethod.Delete, "/api/users/me");
    Assert.Equal(HttpStatusCode.UnprocessableEntity, blocked.StatusCode);
    output.WriteLine(await blocked.Content.ReadAsStringAsync());
    // proposed player deletes the account while a proposal is pending, writer who wrote notes too
    Assert.Equal(HttpStatusCode.NoContent, await player.StatusAsync(HttpMethod.Delete, "/api/users/me"));
    Assert.Equal(HttpStatusCode.NoContent, await writer.StatusAsync(HttpMethod.Delete, "/api/users/me"));
    CampaignDto after = await dm.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}");
    Assert.Null(after.Handover);
    Assert.Equal(0, after.PlayerCount);
    Assert.Empty((await dm.ListAsync<StoryEntryDto>($"/api/campaigns/{campaign.Id}/entries")).Single().Notes);
    // DM who handed over deletes
    ApiClient p2 = await factory.UserAsync("p2");
    await p2.JoinAsync(dm, campaign.Id);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover", new ProposeHandoverDto(await p2.UserIdAsync()));
    await p2.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/handover/accept");
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, "/api/users/me"));
    Assert.Equal(HttpStatusCode.Unauthorized, await dm.StatusAsync(HttpMethod.Get, "/api/campaigns"));
    Assert.Equal(1, (await p2.GetAsync<CampaignDto>($"/api/campaigns/{campaign.Id}")).Role == CampaignRoleEnum.Dm ? 1 : 0);
    // a DM-less campaign's members list must still work (old dm gone, was player row)
    Assert.Equal(HttpStatusCode.OK, await p2.StatusAsync(HttpMethod.Get, $"/api/campaigns/{campaign.Id}/members"));
  }

  [Fact]
  public async Task DeletingAnAttachedCharacterWorks()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    CharacterStateDto character = await player.CreateDraftAsync();
    await player.JoinAsync(dm, campaign.Id, character.Id);
    HttpResponseMessage response = await player.SendAsync(HttpMethod.Delete, $"/api/characters/{character.Id}");
    Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    Assert.Empty((await dm.ListAsync<CampaignMemberDto>($"/api/campaigns/{campaign.Id}/members")).SelectMany(m => m.Characters));
  }

  [Fact]
  public async Task PlayerResponsesNeverContainDmOnlyOrForeignPrivateOrUserSecrets()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    ApiClient other = await factory.UserAsync("other");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);
    await other.JoinAsync(dm, campaign.Id);
    StoryEntryDto secret = await dm.AddEntryAsync(campaign.Id, "TOPSECRETTITLE", true);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/entries/{secret.Id}/notes", new NoteTextDto("SECRETNOTE"));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/private-notes", new NoteTextDto("DMPRIVATE"));
    await other.SendAsync(HttpMethod.Post, $"/api/campaigns/{campaign.Id}/private-notes", new NoteTextDto("OTHERPRIVATE"));
    CreatedInviteDto invite = await dm.InviteAsync(campaign.Id);
    string c = $"/api/campaigns/{campaign.Id}";
    StringBuilder all = new();
    foreach (string route in new[] { "/api/campaigns", c, c + "/entries", c + "/members", c + "/private-notes" })
    {
      all.AppendLine(await player.RawAsync(route));
    }

    string raw = all.ToString();
    foreach (string needle in new[] { "TOPSECRET", "SECRETNOTE", "DMPRIVATE", "OTHERPRIVATE", invite.TokenOf(), "email", "password", "hash" })
    {
      Assert.DoesNotContain(needle, raw, StringComparison.OrdinalIgnoreCase);
    }

    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Get, c + "/invites"));
  }
}
