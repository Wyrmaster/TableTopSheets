using TableTopSheets.Engine.Services;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Checks of the texts of campaigns, entries and notes
/// </summary>
internal static class RequiredText
{
  /// <summary>
  ///   The trimmed text; a missing or blank text is refused
  /// </summary>
  public static string Require(string? value, string label)
    => string.IsNullOrWhiteSpace(value)
      ? throw new RuleViolationException($"{label} is required")
      : value.Trim();
}
