using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class CampaignAccessTests
{
  [Fact]
  public async Task RoleMatrixOfMemberAndDmRequirements()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);

    CampaignAccess dm = await world.As(CampaignWorld.DmId).Access.RequireDmAsync(id);
    CampaignAccess player = await world.As(CampaignWorld.AliceId).Access.RequireMemberAsync(id);
    Assert.Equal(CampaignRoleEnum.Dm, dm.Role);
    Assert.Equal(CampaignRoleEnum.Player, player.Role);

    // a player is a member but no DM: 403
    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.AliceId).Access.RequireDmAsync(id));
    // an outsider gets the same answer as for a campaign that doesn't exist: 404
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Access.RequireMemberAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Access.RequireDmAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.DmId).Access.RequireMemberAsync(Guid.NewGuid()));
  }

  [Fact]
  public async Task NotFoundMessageIsTheSameForMissingAndForNotAMember()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active);

    CampaignNotFoundException hidden = await Assert.ThrowsAsync<CampaignNotFoundException>(
      () => world.As(CampaignWorld.OutsiderId).Access.RequireMemberAsync(id));
    CampaignNotFoundException missing = await Assert.ThrowsAsync<CampaignNotFoundException>(
      () => world.As(CampaignWorld.OutsiderId).Access.RequireMemberAsync(Guid.NewGuid()));
    Assert.Equal(missing.Message, hidden.Message);
  }

  [Theory]
  [InlineData(CampaignStatusEnum.Draft, true)]
  [InlineData(CampaignStatusEnum.Active, true)]
  [InlineData(CampaignStatusEnum.Archived, false)]
  public async Task OnlyArchivedCampaignsAreNotWritable(CampaignStatusEnum status, bool writable)
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(status);
    CampaignSuite dm = world.As(CampaignWorld.DmId);
    CampaignAccess access = await dm.Access.RequireDmAsync(id);

    if (writable)
    {
      dm.Access.RequireWritable(access);
    }
    else
    {
      RuleViolationException problem = Assert.Throws<RuleViolationException>(() => dm.Access.RequireWritable(access));
      Assert.Contains("archived", problem.Message);
    }
  }

  [Fact]
  public async Task RoleIsLookedUpOnEveryCall()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Access.RequireMemberAsync(id);

    await world.As(CampaignWorld.DmId).Members.RemoveAsync(id, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Access.RequireMemberAsync(id));
  }
}
