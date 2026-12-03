using Microsoft.EntityFrameworkCore;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class AccountService(TableTopSheetsContext context, ICurrentUser user): IAccountService
{
  #region Methods

  /// <inheritdoc />
  public async Task DeleteAsync(CancellationToken cancellationToken = default)
  {
    List<string> blocking = await context.Campaigns
      .Where(entry => entry.DmUserId == user.UserId)
      .OrderBy(entry => entry.Name)
      .Select(entry => entry.Name)
      .ToListAsync(cancellationToken);
    if (blocking.Count > 0)
    {
      throw new RuleViolationException($"You are the DM of {string.Join(", ", blocking.Select(name => $"'{name}'"))}; hand the DM role over or delete the campaign first");
    }

    // the cascades of the database remove characters, memberships, notes and proposals
    await context.Users
      .Where(entry => entry.Id == user.UserId)
      .ExecuteDeleteAsync(cancellationToken);
  }

  #endregion
}
