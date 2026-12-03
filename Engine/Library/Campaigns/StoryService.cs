using Microsoft.EntityFrameworkCore;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class StoryService(TableTopSheetsContext context, ICampaignAccess access, TimeProvider time): IStoryService
{
  #region Reading

  /// <inheritdoc />
  public async Task<IReadOnlyList<StoryEntry>> ListAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    return await context.StoryEntries
      .AsNoTracking()
      .Where(entry => entry.CampaignId == campaignId && (found.IsDm || !entry.DmOnly))
      .Include(entry => entry.Notes.OrderBy(note => note.CreatedAt))
      .ThenInclude(note => note.Author)
      .OrderByDescending(entry => entry.Date)
      .ThenByDescending(entry => entry.CreatedAt)
      .ToListAsync(cancellationToken);
  }

  #endregion

  #region Writing

  /// <inheritdoc />
  public async Task<StoryEntry> CreateAsync(Guid campaignId, StoryEntryInput input, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    DateTime now = time.GetUtcNow().UtcDateTime;
    StoryEntry entry = new()
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      Title = RequiredText.Require(input.Title, "Title"),
      Text = input.Text ?? string.Empty,
      Date = input.Date ?? DateOnly.FromDateTime(now),
      DmOnly = input.DmOnly,
      CreatedAt = now,
      UpdatedAt = now,
    };
    context.StoryEntries.Add(entry);
    await context.SaveChangesAsync(cancellationToken);
    return entry;
  }

  /// <inheritdoc />
  public async Task<StoryEntry> UpdateAsync(Guid campaignId, Guid entryId, StoryEntryUpdate update, CancellationToken cancellationToken = default)
  {
    StoryEntry entry = await this.LoadForWriteAsync(campaignId, entryId, cancellationToken);
    if (update.Title != null)
    {
      entry.Title = RequiredText.Require(update.Title, "Title");
    }

    entry.Text = update.Text ?? entry.Text;
    entry.Date = update.Date ?? entry.Date;
    entry.DmOnly = update.DmOnly ?? entry.DmOnly;
    entry.UpdatedAt = time.GetUtcNow().UtcDateTime;
    await context.SaveChangesAsync(cancellationToken);
    return entry;
  }

  /// <inheritdoc />
  public async Task DeleteAsync(Guid campaignId, Guid entryId, CancellationToken cancellationToken = default)
  {
    StoryEntry entry = await this.LoadForWriteAsync(campaignId, entryId, cancellationToken);
    context.StoryEntries.Remove(entry);
    await context.SaveChangesAsync(cancellationToken);
  }

  private async Task<StoryEntry> LoadForWriteAsync(Guid campaignId, Guid entryId, CancellationToken cancellationToken)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    // the campaign id of the route is part of the query, so an id of another campaign reaches nothing
    return await context.StoryEntries.SingleOrDefaultAsync(entry => entry.Id == entryId && entry.CampaignId == campaignId, cancellationToken)
           ?? throw new CampaignNotFoundException("Story entry not found");
  }

  #endregion
}
