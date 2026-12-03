using System.Security.Cryptography;
using System.Text;

namespace TableTopSheets.Engine.Campaigns;

/// <summary>
///   Invite tokens: 32 random bytes as base64url; only the SHA-256 (hex) is stored
/// </summary>
public static class InviteToken
{
  public static string Create()
    => Convert
      .ToBase64String(RandomNumberGenerator.GetBytes(32))
      .Replace('+', '-')
      .Replace('/', '_')
      .TrimEnd('=');

  public static string Hash(string token)
    => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
