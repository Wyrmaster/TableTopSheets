using Microsoft.AspNetCore.Http.HttpResults;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Api.Mapping;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Api.Endpoints;

/// <summary>
///   Invite links: managed by the DM of a campaign, opened and accepted by any signed in user
/// </summary>
public static class InviteEndpoints
{
  #region Constants

  /// <summary>
  ///   Lifetime of an invite when the request names none
  /// </summary>
  private const int DefaultDays = 7;

  #endregion

  #region Methods

  public static IEndpointRouteBuilder MapInviteEndpoints(this IEndpointRouteBuilder routes)
  {
    RouteGroupBuilder campaign = routes
      .MapGroup("/api/campaigns/{campaignId:guid}/invites")
      .WithTags("Invites")
      .WithCampaignProblems()
      .RequireUser();
    campaign
      .MapGet("/", List)
      .WithName("ListInvites")
      .WithSummary("Invites of the campaign with status and dates, never the links (DM only)");
    campaign
      .MapPost("/", Create)
      .WithName("CreateInvite")
      .WithSummary("Create an invite for 1, 7 or 30 days (DM only, Active campaigns only)")
      .WithDescription("The answer carries the link path once; only its hash is stored, a lost link has to be revoked and recreated.");
    campaign
      .MapDelete("/{inviteId:guid}", Revoke)
      .WithName("RevokeInvite")
      .WithSummary("Revoke an open invite (DM only)");

    RouteGroupBuilder link = routes
      .MapGroup("/api/invites")
      .WithTags("Invites")
      .WithCampaignProblems()
      .RequireUser();
    link
      .MapGet("/{token}", Preview)
      .WithName("PreviewInvite")
      .WithSummary("What an invite link leads to: campaign and DM name while it is open, otherwise only its status");
    link
      .MapPost("/{token}/accept", Accept)
      .WithName("AcceptInvite")
      .WithSummary("Join the campaign as a player, optionally with one of the own characters");
    return routes;
  }

  private static async Task<Ok<IReadOnlyList<InviteDto>>> List(IInviteService service, Guid campaignId, CancellationToken cancellationToken)
  {
    IReadOnlyList<InviteInfo> invites = await service.ListAsync(campaignId, cancellationToken);
    return TypedResults.Ok<IReadOnlyList<InviteDto>>(invites
      .Select(CampaignMapper.Invite)
      .ToList());
  }

  private static async Task<Created<CreatedInviteDto>> Create
  (
    IInviteService service,
    TimeProvider time,
    Guid campaignId,
    CreateInviteDto? dto,
    CancellationToken cancellationToken
  )
  {
    CreatedInvite created = await service.CreateAsync(campaignId, dto?.Days ?? DefaultDays, cancellationToken);
    return TypedResults.Created($"/api/campaigns/{campaignId}/invites", CampaignMapper.Created(created, time.GetUtcNow().UtcDateTime));
  }

  private static async Task<NoContent> Revoke(IInviteService service, Guid campaignId, Guid inviteId, CancellationToken cancellationToken)
  {
    await service.RevokeAsync(campaignId, inviteId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<Ok<InvitePreviewDto>> Preview(IInviteService service, string token, CancellationToken cancellationToken)
    => TypedResults.Ok(CampaignMapper.Preview(await service.PreviewAsync(token, cancellationToken)));

  private static async Task<Ok<CampaignDto>> Accept
  (
    IInviteService invites,
    ICampaignService campaigns,
    string token,
    AcceptInviteDto? dto,
    CancellationToken cancellationToken
  )
  {
    Campaign campaign = await invites.AcceptAsync(token, dto?.CharacterId, cancellationToken);
    return TypedResults.Ok(CampaignMapper.Campaign(await campaigns.GetAsync(campaign.Id, cancellationToken)));
  }

  #endregion
}
