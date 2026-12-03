using System.Net;
using TableTopSheets.Api.Contracts;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Story, notes and private notes: what players and other users never get to see
/// </summary>
public sealed class CampaignStoryTests(ApiFactory factory): IClassFixture<ApiFactory>
{
  private static readonly string[] ForbiddenKeys = ["passwordHash", "email", "tokenHash", "externalSubject", "externalIssuer"];

  private async Task<(ApiClient Dm, ApiClient Player, ApiClient Stranger, Guid Id)> StartAsync()
  {
    ApiClient dm = await factory.UserAsync("dm");
    ApiClient player = await factory.UserAsync("player");
    ApiClient stranger = await factory.UserAsync("stranger");
    CampaignDto campaign = await dm.CreateCampaignAsync();
    await player.JoinAsync(dm, campaign.Id);
    return (dm, player, stranger, campaign.Id);
  }

  [Fact]
  public async Task EntriesAreNewestFirstAndKeepTheirText()
  {
    (ApiClient dm, ApiClient player, _, Guid id) = await StartAsync();
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries", new CreateStoryEntryDto("Old", "line 1\nline 2", new DateOnly(2026, 1, 1)));
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries", new CreateStoryEntryDto("New", null, new DateOnly(2026, 5, 1)));

    IReadOnlyList<StoryEntryDto> entries = await player.ListAsync<StoryEntryDto>($"/api/campaigns/{id}/entries");

    Assert.Equal(["New", "Old"], entries.Select(entry => entry.Title));
    Assert.Equal("line 1\nline 2", entries[1].Text);
  }

  [Fact]
  public async Task DmOnlyEntriesAndTheirNotesNeverReachPlayers()
  {
    (ApiClient dm, ApiClient player, _, Guid id) = await StartAsync();
    await dm.AddEntryAsync(id, "Public entry");
    StoryEntryDto secret = await dm.AddEntryAsync(id, "SecretEntryTitle", dmOnly: true);
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries/{secret.Id}/notes", new NoteTextDto("SecretNoteText"));

    string raw = await player.RawAsync($"/api/campaigns/{id}/entries");

    Assert.Contains("Public entry", raw);
    Assert.DoesNotContain("SecretEntryTitle", raw);
    Assert.DoesNotContain("SecretNoteText", raw);
    Assert.DoesNotContain(secret.Id.ToString(), raw);
    Assert.Equal(HttpStatusCode.NotFound, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries/{secret.Id}/notes", new NoteTextDto("peek")));
    Assert.Contains("SecretEntryTitle", await dm.RawAsync($"/api/campaigns/{id}/entries"));
  }

  [Fact]
  public async Task MarkingAnEntryDmOnlyHidesItAndUnmarkingShowsItAgain()
  {
    (ApiClient dm, ApiClient player, _, Guid id) = await StartAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(id, "Toggled");

    await dm.SendAsync(HttpMethod.Patch, $"/api/campaigns/{id}/entries/{entry.Id}", new UpdateStoryEntryDto(DmOnly: true));
    Assert.Empty(await player.ListAsync<StoryEntryDto>($"/api/campaigns/{id}/entries"));
    await dm.SendAsync(HttpMethod.Patch, $"/api/campaigns/{id}/entries/{entry.Id}", new UpdateStoryEntryDto(DmOnly: false));

    Assert.Single(await player.ListAsync<StoryEntryDto>($"/api/campaigns/{id}/entries"));
  }

  [Fact]
  public async Task OnlyTheDmWritesEntriesAndTitleIsRequired()
  {
    (ApiClient dm, ApiClient player, ApiClient stranger, Guid id) = await StartAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(id, "Day");

    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries", new CreateStoryEntryDto("x")));
    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{id}/entries/{entry.Id}", new UpdateStoryEntryDto("x")));
    Assert.Equal(HttpStatusCode.Forbidden, await player.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{id}/entries/{entry.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await stranger.StatusAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries", new CreateStoryEntryDto("x")));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await dm.StatusAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries", new CreateStoryEntryDto(" ")));
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{id}/entries/{entry.Id}"));
  }

  [Fact]
  public async Task NotesShowOnlyAuthorIdAndNameAndFollowTheEditRules()
  {
    (ApiClient dm, ApiClient player, _, Guid id) = await StartAsync();
    StoryEntryDto entry = await dm.AddEntryAsync(id, "Day");
    EntryNoteDto note = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/entries/{entry.Id}/notes", new NoteTextDto("mine"))).ReadAsync<EntryNoteDto>();

    Assert.Equal(await player.UserIdAsync(), note.AuthorId);
    string raw = await dm.RawAsync($"/api/campaigns/{id}/entries");
    Assert.Contains("authorName", raw);
    foreach (string key in ForbiddenKeys)
    {
      Assert.DoesNotContain(key, raw, StringComparison.OrdinalIgnoreCase);
    }

    Assert.Equal(HttpStatusCode.Forbidden, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{id}/notes/{note.Id}", new NoteTextDto("dm edit")));
    EntryNoteDto edited = await (await player.SendAsync(HttpMethod.Patch, $"/api/campaigns/{id}/notes/{note.Id}", new NoteTextDto("changed"))).ReadAsync<EntryNoteDto>();
    Assert.Equal("changed", edited.Text);
    Assert.Equal(HttpStatusCode.NoContent, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{id}/notes/{note.Id}"));
    Assert.Empty((await player.ListAsync<StoryEntryDto>($"/api/campaigns/{id}/entries")).Single().Notes);
  }

  [Fact]
  public async Task PrivateNotesAreNeverReturnedToAnyoneElseTheDmIncluded()
  {
    (ApiClient dm, ApiClient player, ApiClient stranger, Guid id) = await StartAsync();
    PrivateNoteDto note = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/private-notes", new NoteTextDto("PlayerPrivateText"))).ReadAsync<PrivateNoteDto>();
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/private-notes", new NoteTextDto("DmPrivateText"));

    string playerRaw = await player.RawAsync($"/api/campaigns/{id}/private-notes");
    string dmRaw = await dm.RawAsync($"/api/campaigns/{id}/private-notes");

    Assert.Contains("PlayerPrivateText", playerRaw);
    Assert.DoesNotContain("DmPrivateText", playerRaw);
    Assert.Contains("DmPrivateText", dmRaw);
    Assert.DoesNotContain("PlayerPrivateText", dmRaw);
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{id}/private-notes/{note.Id}", new NoteTextDto("x")));
    Assert.Equal(HttpStatusCode.NotFound, await dm.StatusAsync(HttpMethod.Delete, $"/api/campaigns/{id}/private-notes/{note.Id}"));
    Assert.Equal(HttpStatusCode.NotFound, await stranger.StatusAsync(HttpMethod.Get, $"/api/campaigns/{id}/private-notes"));
    foreach (string raw in new[] { await dm.RawAsync($"/api/campaigns/{id}"), await dm.RawAsync($"/api/campaigns/{id}/entries"), await dm.RawAsync($"/api/campaigns/{id}/members") })
    {
      Assert.DoesNotContain("PlayerPrivateText", raw);
    }
  }

  [Fact]
  public async Task PrivateNotesStayReadableWhileArchivedButCannotBeChanged()
  {
    (ApiClient dm, ApiClient player, _, Guid id) = await StartAsync();
    PrivateNoteDto note = await (await player.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/private-notes", new NoteTextDto("mine"))).ReadAsync<PrivateNoteDto>();
    await dm.SendAsync(HttpMethod.Post, $"/api/campaigns/{id}/archive");

    Assert.Single(await player.ListAsync<PrivateNoteDto>($"/api/campaigns/{id}/private-notes"));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Patch, $"/api/campaigns/{id}/private-notes/{note.Id}", new NoteTextDto("late")));
    Assert.Equal(HttpStatusCode.UnprocessableEntity, await player.StatusAsync(HttpMethod.Post, $"/api/campaigns/{id}/private-notes", new NoteTextDto("late")));
  }
}
