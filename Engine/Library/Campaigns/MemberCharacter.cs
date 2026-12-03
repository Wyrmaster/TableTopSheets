namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   A character in a campaign, as far as other members may see it: name, classes and level
/// </summary>
public sealed record MemberCharacter(Guid Id, string Name, int Level, IReadOnlyList<MemberCharacterClass> Classes);
