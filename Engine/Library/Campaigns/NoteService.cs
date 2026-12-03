using Microsoft.EntityFrameworkCore;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class NoteService(TableTopSheetsContext context, ICampaignAccess access, TimeProvider time): INoteService
{
  #region Methods

  /// <inheritdoc />
  public async Task<EntryNote> AddAsync(Guid campaignId, Guid entryId, string text, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    string trimmed = RequiredText.Require(text, "Text");
    // a player asking for a DM-only entry gets the same answer as for an unknown one
    bool visible = await context.StoryEntries
      .AnyAsync(entry => entry.Id == entryId && entry.CampaignId == campaignId && (found.IsDm || !entry.DmOnly), cancellationToken);
    if (!visible)
    {
      throw new CampaignNotFoundException("Story entry not found");
    }

    DateTime now = time.GetUtcNow().UtcDateTime;
    EntryNote note = new()
    {
      Id = Guid.NewGuid(),
      StoryEntryId = entryId,
      AuthorId = found.UserId,
      Text = trimmed,
      CreatedAt = now,
      UpdatedAt = now,
    };
    context.EntryNotes.Add(note);
    await context.SaveChangesAsync(cancellationToken);
    await context.Entry(note).Reference(entry => entry.Author).LoadAsync(cancellationToken);
    return note;
  }

  /// <inheritdoc />
  public async Task<EntryNote> EditAsync(Guid campaignId, Guid noteId, string text, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    string trimmed = RequiredText.Require(text, "Text");
    EntryNote note = await this.LoadVisibleAsync(found, noteId, cancellationToken);
    if (note.AuthorId != found.UserId)
    {
      throw new CampaignForbiddenException("Only the author can edit a note");
    }

    note.Text = trimmed;
    note.UpdatedAt = time.GetUtcNow().UtcDateTime;
    await context.SaveChangesAsync(cancellationToken);
    return note;
  }

  /// <inheritdoc />
  public async Task DeleteAsync(Guid campaignId, Guid noteId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    EntryNote note = await this.LoadVisibleAsync(found, noteId, cancellationToken);
    if (note.AuthorId != found.UserId && !found.IsDm)
    {
      throw new CampaignForbiddenException("Only the author or the DM can delete a note");
    }

    context.EntryNotes.Remove(note);
    await context.SaveChangesAsync(cancellationToken);
  }

  /// <summary>
  ///   The note, when it sits on an entry of this campaign that the current user can see
  /// </summary>
  private async Task<EntryNote> LoadVisibleAsync(CampaignAccess found, Guid noteId, CancellationToken cancellationToken)
    => await context.EntryNotes
         .Include(note => note.Author)
         .SingleOrDefaultAsync(
           note => note.Id == noteId
                   && note.StoryEntry!.CampaignId == found.Campaign.Id
                   && (found.IsDm || !note.StoryEntry.DmOnly),
           cancellationToken)
       ?? throw new CampaignNotFoundException("Note not found");

  #endregion
}
