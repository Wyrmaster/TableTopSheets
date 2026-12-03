namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   A pending offer of the DM role
/// </summary>
public sealed record HandoverInfo(Guid ToUserId, string ToUserName, DateTime CreatedAt);
