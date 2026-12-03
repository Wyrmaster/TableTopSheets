using Microsoft.AspNetCore.Http.HttpResults;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Api.Mapping;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Api.Endpoints;

/// <summary>
///   Members of a campaign, the characters they bring, and the campaigns of a character
/// </summary>
public static class MemberEndpoints
{
  #region Methods

  public static IEndpointRouteBuilder MapMemberEndpoints(this IEndpointRouteBuilder routes)
  {
    RouteGroupBuilder group = routes
      .MapGroup("/api/campaigns/{campaignId:guid}")
      .WithTags("Campaign members")
      .WithCampaignProblems()
      .RequireUser();
    group
      .MapGet("/members", List)
      .WithName("ListCampaignMembers")
      .WithSummary("The DM and the players with their characters (name, classes, level)");
    group
      .MapDelete("/members/me", Leave)
      .WithName("LeaveCampaign")
      .WithSummary("Leave the campaign; own characters stay and are unlinked");
    group
      .MapDelete("/members/{userId:guid}", Remove)
      .WithName("RemoveCampaignMember")
      .WithSummary("Remove a player (DM only)");
    group
      .MapPost("/characters/{characterId:guid}", Attach)
      .WithName("AttachCharacter")
      .WithSummary("Bring an own character into the campaign");
    group
      .MapDelete("/characters/{characterId:guid}", Detach)
      .WithName("DetachCharacter")
      .WithSummary("Take an own character out of the campaign");

    routes
      .MapGroup("/api/characters")
      .WithTags("Characters")
      .WithCharacterProblems()
      .RequireUser()
      .MapGet("/{id:guid}/campaigns", OfCharacter)
      .WithName("ListCharacterCampaigns")
      .WithSummary("Campaigns an own character is part of");
    return routes;
  }

  private static async Task<Ok<IReadOnlyList<CampaignMemberDto>>> List(IMemberService service, Guid campaignId, CancellationToken cancellationToken)
  {
    IReadOnlyList<CampaignMemberInfo> members = await service.ListAsync(campaignId, cancellationToken);
    return TypedResults.Ok<IReadOnlyList<CampaignMemberDto>>(members
      .Select(CampaignMapper.Member)
      .ToList());
  }

  private static async Task<NoContent> Leave(IMemberService service, Guid campaignId, CancellationToken cancellationToken)
  {
    await service.LeaveAsync(campaignId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<NoContent> Remove(IMemberService service, Guid campaignId, Guid userId, CancellationToken cancellationToken)
  {
    await service.RemoveAsync(campaignId, userId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<NoContent> Attach(IMemberService service, Guid campaignId, Guid characterId, CancellationToken cancellationToken)
  {
    await service.AttachAsync(campaignId, characterId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<NoContent> Detach(IMemberService service, Guid campaignId, Guid characterId, CancellationToken cancellationToken)
  {
    await service.DetachAsync(campaignId, characterId, cancellationToken);
    return TypedResults.NoContent();
  }

  private static async Task<Ok<IReadOnlyList<CharacterCampaignDto>>> OfCharacter(IMemberService service, Guid id, CancellationToken cancellationToken)
  {
    IReadOnlyList<Campaign> campaigns = await service.CampaignsOfCharacterAsync(id, cancellationToken);
    return TypedResults.Ok<IReadOnlyList<CharacterCampaignDto>>(campaigns
      .Select(CampaignMapper.OfCharacter)
      .ToList());
  }

  #endregion
}
