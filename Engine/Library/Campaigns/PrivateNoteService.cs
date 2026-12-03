using Microsoft.EntityFrameworkCore;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class PrivateNoteService(TableTopSheetsContext context, ICampaignAccess access, TimeProvider time): IPrivateNoteService
{
  #region Methods

  /// <inheritdoc />
  public async Task<IReadOnlyList<PrivateNote>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    return await context.PrivateNotes
      .AsNoTracking()
      .Where(note => note.CampaignId == campaignId && note.AuthorId == found.UserId)
      .OrderByDescending(note => note.CreatedAt)
      .ToListAsync(cancellationToken);
  }

  /// <inheritdoc />
  public async Task<PrivateNote> AddAsync(Guid campaignId, string text, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    DateTime now = time.GetUtcNow().UtcDateTime;
    PrivateNote note = new()
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      AuthorId = found.UserId,
      Text = RequiredText.Require(text, "Text"),
      CreatedAt = now,
      UpdatedAt = now,
    };
    context.PrivateNotes.Add(note);
    await context.SaveChangesAsync(cancellationToken);
    return note;
  }

  /// <inheritdoc />
  public async Task<PrivateNote> EditAsync(Guid campaignId, Guid noteId, string text, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    string trimmed = RequiredText.Require(text, "Text");
    PrivateNote note = await this.LoadOwnAsync(found, noteId, cancellationToken);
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
    context.PrivateNotes.Remove(await this.LoadOwnAsync(found, noteId, cancellationToken));
    await context.SaveChangesAsync(cancellationToken);
  }

  /// <summary>
  ///   A note of someone else is reported as not found, so its existence is not revealed
  /// </summary>
  private async Task<PrivateNote> LoadOwnAsync(CampaignAccess found, Guid noteId, CancellationToken cancellationToken)
    => await context.PrivateNotes
         .SingleOrDefaultAsync(
           note => note.Id == noteId && note.CampaignId == found.Campaign.Id && note.AuthorId == found.UserId,
           cancellationToken)
       ?? throw new CampaignNotFoundException("Note not found");

  #endregion
}
