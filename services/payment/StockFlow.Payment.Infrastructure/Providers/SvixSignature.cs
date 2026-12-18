using System.Security.Cryptography;
using System.Text;

namespace StockFlow.Payment.Infrastructure.Providers;

/// <summary>
/// Verifies Svix-style webhook signatures, the scheme Stitch webhooks use: HMAC-SHA256 over
/// <c>{svix-id}.{svix-timestamp}.{raw body}</c> keyed with the base64 part of a <c>whsec_</c> secret,
/// sent base64-encoded as <c>v1,&lt;signature&gt;</c> (several, space separated, during key rotation).
/// </summary>
public static class SvixSignature
{
    public static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public static bool IsValid(
        string secret,
        string messageId,
        string timestamp,
        string signatureHeader,
        string rawBody,
        DateTimeOffset now)
    {
        if (!long.TryParse(timestamp, out var seconds))
        {
            return false;
        }

        // Rejects replays of old deliveries.
        var age = now - DateTimeOffset.FromUnixTimeSeconds(seconds);
        if (age.Duration() > Tolerance)
        {
            return false;
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(secret.StartsWith("whsec_", StringComparison.Ordinal) ? secret["whsec_".Length..] : secret);
        }
        catch (FormatException)
        {
            return false;
        }

        var expected = HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{messageId}.{timestamp}.{rawBody}"));

        foreach (var candidate in signatureHeader.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = candidate.Split(',', 2);
            if (parts.Length != 2 || parts[0] != "v1")
            {
                continue;
            }

            try
            {
                if (CryptographicOperations.FixedTimeEquals(expected, Convert.FromBase64String(parts[1])))
                {
                    return true;
                }
            }
            catch (FormatException)
            {
                // Malformed candidate: try the next one.
            }
        }

        return false;
    }
}
