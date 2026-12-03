using TableTopSheets.Api.Authentication;

namespace TableTopSheets.Api.Endpoints;

public static class EndpointConventions
{
  #region Methods

  /// <summary>
  ///   Document the problem responses every endpoint of a group can answer with (400 invalid query or body, 422 rule violation)
  /// </summary>
  public static RouteGroupBuilder WithRuleProblems(this RouteGroupBuilder group)
  {
    group.ProducesValidationProblem(StatusCodes.Status400BadRequest);
    group.ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);
    return group;
  }

  /// <summary>
  ///   Additionally document 404 for endpoints addressing a character
  /// </summary>
  public static RouteGroupBuilder WithCharacterProblems(this RouteGroupBuilder group)
  {
    group.WithRuleProblems();
    group.ProducesProblem(StatusCodes.Status404NotFound);
    return group;
  }

  /// <summary>
  ///   Additionally document 403 (member without the right role) and 404 (unknown campaign or not a member) for endpoints addressing a campaign
  /// </summary>
  public static RouteGroupBuilder WithCampaignProblems(this RouteGroupBuilder group)
  {
    group.WithRuleProblems();
    group.ProducesProblem(StatusCodes.Status403Forbidden);
    group.ProducesProblem(StatusCodes.Status404NotFound);
    return group;
  }

  /// <summary>
  ///   Require a bearer token and resolve its user (401 otherwise); character endpoints only see the characters of that user
  /// </summary>
  public static RouteGroupBuilder RequireUser(this RouteGroupBuilder group)
  {
    group.RequireAuthorization();
    group.AddEndpointFilter<CurrentUserFilter>();
    group.ProducesProblem(StatusCodes.Status401Unauthorized);
    return group;
  }

  #endregion
}
