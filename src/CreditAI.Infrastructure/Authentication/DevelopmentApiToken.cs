using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CreditAI.Infrastructure.Authentication;

/// <summary>
/// Bearer token partilhado entre Web (Identity) e API em modo Development.
/// </summary>
public static class DevelopmentApiToken
{
    public const string DefaultSigningKey = "creditai-dev-signing-key-local-only";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Create(string email, IEnumerable<string> roles, string signingKey, TimeSpan? lifetime = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(signingKey);

        var payload = new TokenPayload(
            email.Trim(),
            roles.Where(r => !string.IsNullOrWhiteSpace(r)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            DateTimeOffset.UtcNow.Add(lifetime ?? TimeSpan.FromHours(12)).ToUnixTimeSeconds());

        var payloadBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload, JsonOptions));
        var payloadSegment = Base64UrlEncode(payloadBytes);
        var signatureSegment = Base64UrlEncode(ComputeSignature(payloadSegment, signingKey));
        return $"{payloadSegment}.{signatureSegment}";
    }

    public static bool TryValidate(string token, string signingKey, out ClaimsPrincipal? principal)
    {
        principal = null;
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(signingKey))
            return false;

        var parts = token.Split('.');
        if (parts.Length != 2)
            return false;

        var expectedSignature = Base64UrlEncode(ComputeSignature(parts[0], signingKey));
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedSignature),
                Encoding.UTF8.GetBytes(parts[1])))
            return false;

        TokenPayload? payload;
        try
        {
            var json = Encoding.UTF8.GetString(Base64UrlDecode(parts[0]));
            payload = JsonSerializer.Deserialize<TokenPayload>(json, JsonOptions);
        }
        catch
        {
            return false;
        }

        if (payload is null
            || string.IsNullOrWhiteSpace(payload.Email)
            || payload.Exp < DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return false;

        var identity = new ClaimsIdentity("DevelopmentApiToken");
        identity.AddClaim(new Claim(ClaimTypes.Name, payload.Email));
        identity.AddClaim(new Claim("preferred_username", payload.Email));
        foreach (var role in payload.Roles)
        {
            identity.AddClaim(new Claim(ClaimTypes.Role, role));
            identity.AddClaim(new Claim("roles", role));
        }

        principal = new ClaimsPrincipal(identity);
        return true;
    }

    private static byte[] ComputeSignature(string payloadSegment, string signingKey)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(signingKey));
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadSegment));
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string segment)
    {
        var padded = segment.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2: padded += "=="; break;
            case 3: padded += "="; break;
        }
        return Convert.FromBase64String(padded);
    }

    private sealed record TokenPayload(string Email, string[] Roles, long Exp);
}
