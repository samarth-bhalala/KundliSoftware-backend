using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KundliSoftware.Services;
public interface IRazorpayService { Task<string> CreateOrderAsync(long amount, CancellationToken ct); }
public sealed class RazorpayService(IHttpClientFactory clients, IConfiguration config) : IRazorpayService
{
    public async Task<string> CreateOrderAsync(long amount, CancellationToken ct)
    {
        var key = config["Razorpay:KeyId"] ?? throw new InvalidOperationException("Razorpay is not configured.");
        var secret = config["Razorpay:KeySecret"] ?? throw new InvalidOperationException("Razorpay is not configured.");
        var client = clients.CreateClient("Razorpay");
        var request = new HttpRequestMessage(HttpMethod.Post, "v1/orders") { Content = JsonContent.Create(new { amount, currency = "INR", receipt = Guid.NewGuid().ToString("N") }) };
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{key}:{secret}")); request.Headers.Authorization = new("Basic", auth);
        var response = await client.SendAsync(request, ct); response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(ct);
        return json.GetProperty("id").GetString()!;
    }
    public static bool VerifySignature(string rawBody, string signature, string secret)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var expected = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(rawBody))).ToLowerInvariant();
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature));
    }
}