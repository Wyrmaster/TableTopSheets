using Microsoft.AspNetCore.Http.HttpResults;
using TableTopSheets.Api.Contracts;
using TableTopSheets.Api.Mapping;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Api.Endpoints;

/// <summary>
///   Campaigns of the signed in user and their lifecycle
/// </summary>
public static class CampaignEndpoints
{
  #region Methods

  public static RouteGroupBuilder MapCampaignEndpoints(this IEndpointRouteBuilder routes)
  {
    RouteGroupBuilder group = routes
      .MapGroup("/api/campaigns")
      .WithTags("Campaigns")
      .WithCampaignProblems()
      .RequireUser();

    group
      .MapGet("/", List)
      .WithName("ListCampaigns")
      .WithSummary("Campaigns the signed in user runs or plays in");
    group
      .MapPost("/", Create)
      .WithName("CreateCampaign")
      .WithSummary("Create a Draft campaign; the creator is its DM");
    group
      .MapGet("/{id:guid}", Get)
      .WithName("GetCampaign")
      .WithSummary("A campaign (members only; 404 for everybody else)");
    group
      .MapPatch("/{id:guid}", Update)
      .WithName("UpdateCampaign")
      .WithSummary("Change name and description (DM only, not while archived)");
    group
      .MapDelete("/{id:guid}", Delete)
      .WithName("DeleteCampaign")
      .WithSummary("Delete an archived campaign with everything in it (DM only); characters stay");
    group
      .MapPost("/{id:guid}/start", Start)
      .WithName("StartCampaign")
      .WithSummary("Draft to Active (DM only)");
    group
      .MapPost("/{id:guid}/archive", Archive)
      .WithName("ArchiveCampaign")
      .WithSummary("Active to Archived (DM only); revokes open invites");
    group
      .MapPost("/{id:guid}/reactivate", Reactivate)
      .WithName("ReactivateCampaign")
      .WithSummary("Archived to Active (DM only)");
    return group;
  }

  private static async Task<Ok<IReadOnlyList<CampaignSummaryDto>>> List(ICampaignService service, CancellationToken cancellationToken)
  {
    IReadOnlyList<CampaignListItem> items = await service.ListAsync(cancellationToken);
    return TypedResults.Ok<IReadOnlyList<CampaignSummaryDto>>(items
      .Select(CampaignMapper.Summary)
      .ToList());
  }

  private static async Task<Created<CampaignDto>> Create(ICampaignService service, CreateCampaignDto dto, CancellationToken cancellationToken)
  {
    Campaign campaign = await service.CreateAsync(dto.Name, dto.Description, cancellationToken);
    return TypedResults.Created($"/api/campaigns/{campaign.Id}", CampaignMapper.Campaign(await service.GetAsync(campaign.Id, cancellationToken)));
  }

  private static async Task<Ok<CampaignDto>> Get(ICampaignService service, Guid id, CancellationToken cancellationToken)
    => TypedResults.Ok(CampaignMapper.Campaign(await service.GetAsync(id, cancellationToken)));

  private static async Task<Ok<CampaignDto>> Update(ICampaignService service, Guid id, UpdateCampaignDto dto, CancellationToken cancellationToken)
  {
    await service.UpdateAsync(id, new CampaignUpdate(dto.Name, dto.Description), cancellationToken);
    return TypedResults.Ok(CampaignMapper.Campaign(await service.GetAsync(id, cancellationToken)));
  }

  private static async Task<NoContent> Delete(ICampaignService service, Guid id, CancellationToken cancellationToken)
  {
    await service.DeleteAsync(id, cancellationToken);
    return TypedResults.NoContent();
  }

  private static Task<Ok<CampaignDto>> Start(ICampaignService service, Guid id, CancellationToken cancellationToken)
    => Transition(service, id, () => service.StartAsync(id, cancellationToken), cancellationToken);

  private static Task<Ok<CampaignDto>> Archive(ICampaignService service, Guid id, CancellationToken cancellationToken)
    => Transition(service, id, () => service.ArchiveAsync(id, cancellationToken), cancellationToken);

  private static Task<Ok<CampaignDto>> Reactivate(ICampaignService service, Guid id, CancellationToken cancellationToken)
    => Transition(service, id, () => service.ReactivateAsync(id, cancellationToken), cancellationToken);

  private static async Task<Ok<CampaignDto>> Transition(ICampaignService service, Guid id, Func<Task<Campaign>> change, CancellationToken cancellationToken)
  {
    await change();
    return TypedResults.Ok(CampaignMapper.Campaign(await service.GetAsync(id, cancellationToken)));
  }

  #endregion
}
