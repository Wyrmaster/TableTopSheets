using Microsoft.AspNetCore.Http.HttpResults;
using TableTopSheets.Engine.Campaigns;

namespace TableTopSheets.Api.Endpoints;

/// <summary>
///   Deleting the account of the signed in user
/// </summary>
public static class AccountEndpoints
{
  #region Methods

  public static RouteGroupBuilder MapAccountEndpoints(this IEndpointRouteBuilder routes)
  {
    RouteGroupBuilder group = routes
      .MapGroup("/api/users")
      .WithTags("Users")
      .WithRuleProblems()
      .RequireUser();
    group
      .MapDelete("/me", Delete)
      .WithName("DeleteCurrentUser")
      .WithSummary("Delete the account with its characters, memberships and notes")
      .WithDescription("422 while the user is DM of a campaign; the answer names those campaigns.");
    return group;
  }

  private static async Task<NoContent> Delete(IAccountService service, CancellationToken cancellationToken)
  {
    await service.DeleteAsync(cancellationToken);
    return TypedResults.NoContent();
  }

  #endregion
}
