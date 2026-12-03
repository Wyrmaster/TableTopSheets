using Microsoft.AspNetCore.Http.HttpResults;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Api.Mapping;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Api.Endpoints;

/// <summary>
///   The story of a campaign, the notes on its entries and the private notes of the signed in user
/// </summary>
public static class StoryEndpoints
{
  #region Methods

  public static RouteGroupBuilder MapStoryEndpoints(this IEndpointRouteBuilder routes)
  {
    RouteGroupBuilder group = routes
      .MapGroup("/api/campaigns/{campaignId:guid}")
      .WithTags("Campaign story")
      .WithCampaignProblems()
      .RequireUser();

    group
      .MapGet("/entries", ListEntries)
      .WithName("ListStoryEntries")
      .WithSummary("Story entries newest first with their notes; players never get DM-only entries");
    group
      .MapPost("/entries", CreateEntry)
      .WithName("CreateStoryEntry")
      .WithSummary("Add a story entry (DM only)");
    group
      .MapPatch("/entries/{entryId:guid}", UpdateEntry)
      .WithName("UpdateStoryEntry")
      .WithSummary("Change a story entry, also its DM-only mark (DM only)");
    group
      .MapDelete("/entries/{entryId:guid}", DeleteEntry)
      .WithName("DeleteStoryEntry")
      .WithSummary("Delete a story entry with its notes (DM only)");

    group
      .MapPost("/entries/{entryId:guid}/notes", AddNote)
      .WithName("AddEntryNote")
      .WithSummary("Add a note to an entry the user can see");
    group
      .MapPatch("/notes/{noteId:guid}", EditNote)
      .WithName("EditEntryNote")
      .WithSummary("Edit an own note");
    group
      .MapDelete("/notes/{noteId:guid}", DeleteNote)
      .WithName("DeleteEntryNote")
      .WithSummary("Delete an own note; the DM can delete any note");

    group
      .MapGet("/private-notes", ListPrivateNotes)
      .WithName("ListPrivateNotes")
      .WithSummary("The private notes of the signed in user in this campaign");
    group
      .MapPost("/private-notes", AddPrivateNote)
      .WithName("AddPrivateNote")
      .WithSummary("Add a private note");
    group
      .MapPatch("/private-notes/{noteId:guid}", EditPrivateNote)
      .WithName("EditPrivateNote")
      .WithSummary("Edit an own private note");
    group
      .MapDelete("/private-notes/{noteId:guid}", DeletePrivateNote)
      .WithName("DeletePrivateNote")
      .WithSummary("Delete an own private note");
    return group;
  }

  private static async Task<Ok<IReadOnlyList<StoryEntryDto>>> ListEntries(IStoryService service, Guid campaignId, CancellationToken cancellationToken)
  {
    IReadOnlyList<StoryEntry> entries = await service.ListAsync(campaignId, cancellationToken);
    return TypedResults.Ok<IReadOnlyList<StoryEntryDto>>(entries
      .Select(CampaignMapper.Entry)
      .ToList());
  }

  private static async Task<Created<StoryEntryDto>> CreateEntry(IStoryService service, Guid campaignId, CreateStoryEntryDto dto, CancellationToken cancellationToken)
  {
    StoryEntry entry = await service.CreateAsync(campaignId, new StoryEntryInput(dto.Title, dto.Text, dto.Date, dto.DmOnly), cancellationToken);
    return TypedResults.Created($"/api/campaigns/{campaignId}/entries", CampaignMapper.Entry(entry));
  }

  private static async Task<Ok<StoryEntryDto>> UpdateEntry
  (
    IStoryService service,
    Guid campaignId,
    Guid entryId,
    UpdateStoryEntryDto dto,
    CancellationToken cancellationToken
  )
  {
    StoryEntry entry = await service.UpdateAsync(campaignId, entryId, new StoryEntryUpdate(dto.Title, dto.Text, dto.Date, dto.DmOnly), cancellationToken);
    return TypedResults.Ok(CampaignMapper.Entry(entry));
  }

  private static async Task<NoContent> DeleteEntry(IStoryService service, Guid campaignId, Guid entryId, CancellationToken cancellationToken)
  {
    await service.DeleteAsync(campaignId, entryId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<Created<EntryNoteDto>> AddNote(INoteService service, Guid campaignId, Guid entryId, NoteTextDto dto, CancellationToken cancellationToken)
  {
    EntryNote note = await service.AddAsync(campaignId, entryId, dto.Text, cancellationToken);
    return TypedResults.Created($"/api/campaigns/{campaignId}/notes/{note.Id}", CampaignMapper.Note(note));
  }

  private static async Task<Ok<EntryNoteDto>> EditNote(INoteService service, Guid campaignId, Guid noteId, NoteTextDto dto, CancellationToken cancellationToken)
    => TypedResults.Ok(CampaignMapper.Note(await service.EditAsync(campaignId, noteId, dto.Text, cancellationToken)));

  private static async Task<NoContent> DeleteNote(INoteService service, Guid campaignId, Guid noteId, CancellationToken cancellationToken)
  {
    await service.DeleteAsync(campaignId, noteId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<Ok<IReadOnlyList<PrivateNoteDto>>> ListPrivateNotes(IPrivateNoteService service, Guid campaignId, CancellationToken cancellationToken)
  {
    IReadOnlyList<PrivateNote> notes = await service.ListAsync(campaignId, cancellationToken);
    return TypedResults.Ok<IReadOnlyList<PrivateNoteDto>>(notes
      .Select(CampaignMapper.PrivateNote)
      .ToList());
  }

  private static async Task<Created<PrivateNoteDto>> AddPrivateNote(IPrivateNoteService service, Guid campaignId, NoteTextDto dto, CancellationToken cancellationToken)
  {
    PrivateNote note = await service.AddAsync(campaignId, dto.Text, cancellationToken);
    return TypedResults.Created($"/api/campaigns/{campaignId}/private-notes/{note.Id}", CampaignMapper.PrivateNote(note));
  }

  private static async Task<Ok<PrivateNoteDto>> EditPrivateNote(IPrivateNoteService service, Guid campaignId, Guid noteId, NoteTextDto dto, CancellationToken cancellationToken)
    => TypedResults.Ok(CampaignMapper.PrivateNote(await service.EditAsync(campaignId, noteId, dto.Text, cancellationToken)));

  private static async Task<NoContent> DeletePrivateNote(IPrivateNoteService service, Guid campaignId, Guid noteId, CancellationToken cancellationToken)
  {
    await service.DeleteAsync(campaignId, noteId, cancellationToken);
    return TypedResults.NoContent();
  }

  #endregion
}
