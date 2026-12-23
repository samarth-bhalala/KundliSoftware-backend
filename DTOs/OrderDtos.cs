using System.ComponentModel.DataAnnotations;

namespace KundliSoftware.DTOs;

public sealed class CreateOrderRequest
{
    [Range(1, int.MaxValue)] public int ProductId { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(30)] public string Gender { get; set; } = "";
    [Required] public DateOnly DateOfBirth { get; set; }
    [Required] public TimeOnly TimeOfBirth { get; set; }
    [Required, StringLength(100)] public string BirthCity { get; set; } = "";
    [Required, StringLength(100)] public string BirthState { get; set; } = "";
    [Required, StringLength(100)] public string BirthCountry { get; set; } = "";
    [Required, Phone] public string CustomerWhatsApp { get; set; } = "";
    [Required, EmailAddress] public string CustomerEmail { get; set; } = "";
    [Range(typeof(bool), "true", "true")] public bool ConsentGiven { get; set; }
}
public sealed record CreateOrderResponse(Guid PublicId, string RazorpayOrderId, string RazorpayKeyId, long Amount, string Currency);
public sealed record OrderStatusResponse(string PaymentStatus);
public sealed record VerifyPaymentRequest(string RazorpayOrderId, string RazorpayPaymentId, string RazorpaySignature);
public sealed record LoginRequest(string Username, string Password);
public sealed record LoginResponse(string Token);
public sealed record AdminOrderResponse(int Id, Guid PublicId, int ProductId, string Name, string Gender, DateOnly DateOfBirth, TimeOnly TimeOfBirth, string BirthCity, string BirthState, string BirthCountry, string CustomerWhatsApp, string CustomerEmail, long Amount, string? RazorpayPaymentId, string PaymentStatus, string DeliveryStatus, bool HasPdf, DateTimeOffset CreatedAt, DateTimeOffset? PaidAt);
public sealed record CustomerLoginRequest([property: Required, EmailAddress] string Email);
public sealed record VerifyCustomerLoginRequest(
    [property: Required, EmailAddress] string Email,
    [property: Required, RegularExpression(@"^\d{6}$")] string Code);
public sealed record CustomerLoginCodeResponse(string Message);
public sealed record ProductRequest(string Name, string? Description, long PricePaise, bool IsActive = true);
public sealed record ProductResponse(int Id, string Name, string? Description, long PricePaise, bool IsActive);
