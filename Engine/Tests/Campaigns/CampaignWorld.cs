using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;
using TableTopSheets.Persistence.Entity.Characters;
using TableTopSheets.Persistence.Entity.Users;

namespace TableTopSheets.Engine.Tests.Campaigns;

/// <summary>
///   In-memory SQLite database with a few users (no rules seed needed) for the campaign services. Every
///   <see cref="As" /> call gets a new context, like every API request does
/// </summary>
public sealed class CampaignWorld: IAsyncDisposable
{
  #region Constants

  public static readonly Guid DmId = Guid.Parse("00000000-0000-0000-0000-0000000000d1");
  public static readonly Guid AliceId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");
  public static readonly Guid BobId = Guid.Parse("00000000-0000-0000-0000-0000000000b1");
  public static readonly Guid OutsiderId = Guid.Parse("00000000-0000-0000-0000-0000000000f1");

  #endregion

  #region Fields

  private readonly SqliteConnection _connection;

  #endregion

  #region Constructor

  private CampaignWorld(SqliteConnection connection)
  {
    this._connection = connection;
  }

  #endregion

  #region Properties

  public TestTime Time { get; } = new();

  #endregion

  #region Factory Methods

  public static async Task<CampaignWorld> CreateAsync()
  {
    SqliteConnection connection = new("DataSource=:memory:");
    await connection.OpenAsync();
    CampaignWorld world = new(connection);
    await using TableTopSheetsContext context = world.Read();
    await context.Database.EnsureCreatedAsync();
    foreach ((Guid id, string name) in new[] { (DmId, "dm"), (AliceId, "alice"), (BobId, "bob"), (OutsiderId, "outsider") })
    {
      context.Users.Add(new User { Id = id, UserName = name, CreatedAt = world.Time.GetUtcNow().UtcDateTime });
    }

    await context.SaveChangesAsync();
    return world;
  }

  #endregion

  #region Helpers

  public TableTopSheetsContext Read()
    => new(new DbContextOptionsBuilder<TableTopSheetsContext>().UseSqlite(this._connection).Options);

  public CampaignSuite As(Guid userId) => new(this.Read(), userId, this.Time);

  public async Task<Guid> AddUserAsync(string name)
  {
    await using TableTopSheetsContext context = this.Read();
    User user = new() { Id = Guid.NewGuid(), UserName = name, CreatedAt = this.Time.GetUtcNow().UtcDateTime };
    context.Users.Add(user);
    await context.SaveChangesAsync();
    return user.Id;
  }

  /// <summary>
  ///   Campaign of the DM in the given status; the given users are players of it (added directly, not through invites)
  /// </summary>
  public async Task<Guid> CreateCampaignAsync(CampaignStatusEnum status, params Guid[] players)
  {
    CampaignSuite dm = this.As(DmId);
    Campaign campaign = await dm.Campaigns.CreateAsync("Lost Mine", "A start");
    await this.AddMembersAsync(campaign.Id, players);
    if (status != CampaignStatusEnum.Draft)
    {
      await this.As(DmId).Campaigns.StartAsync(campaign.Id);
    }

    if (status == CampaignStatusEnum.Archived)
    {
      await this.As(DmId).Campaigns.ArchiveAsync(campaign.Id);
    }

    return campaign.Id;
  }

  public async Task AddMembersAsync(Guid campaignId, params Guid[] players)
  {
    await using TableTopSheetsContext context = this.Read();
    foreach (Guid player in players)
    {
      context.CampaignMembers.Add(new CampaignMember
      {
        Id = Guid.NewGuid(),
        CampaignId = campaignId,
        UserId = player,
        JoinedAt = this.Time.GetUtcNow().UtcDateTime,
      });
    }

    await context.SaveChangesAsync();
  }

  /// <summary>
  ///   Moves a campaign to a status without the lifecycle rules (to prepare data that archiving would void)
  /// </summary>
  public async Task SetStatusAsync(Guid campaignId, CampaignStatusEnum status)
  {
    await using TableTopSheetsContext context = this.Read();
    await context.Campaigns
      .Where(entry => entry.Id == campaignId)
      .ExecuteUpdateAsync(setters => setters.SetProperty(entry => entry.Status, status));
  }

  public async Task<Guid> AddCharacterAsync(Guid ownerId, string name = "Hero")
  {
    await using TableTopSheetsContext context = this.Read();
    Character character = new() { Id = Guid.NewGuid(), OwnerId = ownerId, Name = name };
    context.Characters.Add(character);
    await context.SaveChangesAsync();
    return character.Id;
  }

  #endregion

  #region IAsyncDisposable

  public async ValueTask DisposeAsync() => await this._connection.DisposeAsync();

  #endregion
}
