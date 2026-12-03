using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Api.Tests.Campaigns;

/// <summary>
///   Database shortcuts for states the API cannot reach (an invite that expired, an invite past the seat check)
/// </summary>
public static class CampaignFactoryExtensions
{
  public static async Task ExpireInviteAsync(this ApiFactory factory, Guid inviteId)
  {
    using IServiceScope scope = factory.Services.CreateScope();
    TableTopSheetsContext context = scope.ServiceProvider.GetRequiredService<TableTopSheetsContext>();
    DateTime past = DateTime.UtcNow.AddDays(-1);
    await context.CampaignInvites
      .Where(entry => entry.Id == inviteId)
      .ExecuteUpdateAsync(setters => setters.SetProperty(entry => entry.ExpiresAt, past));
  }

  public static async Task InsertInviteAsync(this ApiFactory factory, Guid campaignId, Guid createdById, string token)
  {
    using IServiceScope scope = factory.Services.CreateScope();
    TableTopSheetsContext context = scope.ServiceProvider.GetRequiredService<TableTopSheetsContext>();
    context.CampaignInvites.Add(new CampaignInvite
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      TokenHash = InviteToken.Hash(token),
      CreatedById = createdById,
      CreatedAt = DateTime.UtcNow,
      ExpiresAt = DateTime.UtcNow.AddDays(7),
    });
    await context.SaveChangesAsync();
  }

  /// <summary>
  ///   Makes a user a player directly, past the invite and seat checks of the API
  /// </summary>
  public static async Task AddPlayerAsync(this ApiFactory factory, Guid campaignId, Guid userId)
  {
    using IServiceScope scope = factory.Services.CreateScope();
    TableTopSheetsContext context = scope.ServiceProvider.GetRequiredService<TableTopSheetsContext>();
    context.CampaignMembers.Add(new CampaignMember
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      UserId = userId,
      JoinedAt = DateTime.UtcNow,
    });
    await context.SaveChangesAsync();
  }
}
