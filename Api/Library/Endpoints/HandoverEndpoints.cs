using Microsoft.AspNetCore.Http.HttpResults;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Engine.Campaigns;

namespace TableTopSheets.Api.Endpoints;

/// <summary>
///   Handing the DM role of a campaign to a player
/// </summary>
public static class HandoverEndpoints
{
  #region Methods

  public static RouteGroupBuilder MapHandoverEndpoints(this IEndpointRouteBuilder routes)
  {
    RouteGroupBuilder group = routes
      .MapGroup("/api/campaigns/{campaignId:guid}/handover")
      .WithTags("Campaign handover")
      .WithCampaignProblems()
      .RequireUser();
    group
      .MapPost("/", Propose)
      .WithName("ProposeHandover")
      .WithSummary("Offer the DM role to a player (DM only, not while archived)");
    group
      .MapDelete("/", Withdraw)
      .WithName("WithdrawHandover")
      .WithSummary("Withdraw the pending offer (DM only)");
    group
      .MapPost("/accept", Accept)
      .WithName("AcceptHandover")
      .WithSummary("The offered player becomes DM, the old DM a player");
    group
      .MapPost("/decline", Decline)
      .WithName("DeclineHandover")
      .WithSummary("The offered player declines");
    return group;
  }

  private static async Task<NoContent> Propose(IHandoverService service, Guid campaignId, ProposeHandoverDto dto, CancellationToken cancellationToken)
  {
    await service.ProposeAsync(campaignId, dto.ToUserId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<NoContent> Withdraw(IHandoverService service, Guid campaignId, CancellationToken cancellationToken)
  {
    await service.WithdrawAsync(campaignId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<NoContent> Accept(IHandoverService service, Guid campaignId, CancellationToken cancellationToken)
  {
    await service.AcceptAsync(campaignId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<NoContent> Decline(IHandoverService service, Guid campaignId, CancellationToken cancellationToken)
  {
    await service.DeclineAsync(campaignId, cancellationToken);
    return TypedResults.NoContent();
  }

  #endregion
}
