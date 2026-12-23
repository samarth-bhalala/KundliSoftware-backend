using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;

namespace KundliSoftware.Services;

public sealed class CustomerLoginCodeService(IMemoryCache cache, IConfiguration config)
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(5);
    private const int MaxAttempts = 5;

    public string Issue(string email)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        cache.Set(CacheKey(email), new CodeEntry(Hash(email, code)), CodeLifetime);
        return code;
    }

    public bool TryConsume(string email, string code)
    {
        if (!cache.TryGetValue<CodeEntry>(CacheKey(email), out var entry) || entry is null)
        {
            return false;
        }

        lock (entry.SyncRoot)
        {
            if (entry.Used)
            {
                return false;
            }

            var candidate = Hash(email, code);
            if (!CryptographicOperations.FixedTimeEquals(entry.CodeHash, candidate))
            {
                entry.Attempts++;
                if (entry.Attempts >= MaxAttempts)
                {
                    entry.Used = true;
                    cache.Remove(CacheKey(email));
                }
                return false;
            }

            entry.Used = true;
            cache.Remove(CacheKey(email));
            return true;
        }
    }

    private string CacheKey(string email) => $"customer-login-code:{email.Trim().ToLowerInvariant()}";

    private byte[] Hash(string email, string code)
    {
        var signingKey = config["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is required to protect login codes.");
        var payload = Encoding.UTF8.GetBytes($"{email.Trim().ToLowerInvariant()}:{code}");
        return HMACSHA256.HashData(Encoding.UTF8.GetBytes(signingKey), payload);
    }

    private sealed class CodeEntry(byte[] codeHash)
    {
        public byte[] CodeHash { get; } = codeHash;
        public object SyncRoot { get; } = new();
        public int Attempts { get; set; }
        public bool Used { get; set; }
    }
}
