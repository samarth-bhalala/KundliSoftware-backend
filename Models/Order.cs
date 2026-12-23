namespace KundliSoftware.Models;

public enum PaymentStatus { Pending, Paid, Failed }
public enum DeliveryStatus { Pending, Sent }

public sealed class Order
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Gender { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public TimeOnly TimeOfBirth { get; set; }
    public required string BirthCity { get; set; }
    public required string BirthState { get; set; }
    public required string BirthCountry { get; set; }
    public required string CustomerWhatsApp { get; set; }
    public required string CustomerEmail { get; set; }
    public bool ConsentGiven { get; set; }
    public long Amount { get; set; }
    public required string RazorpayOrderId { get; set; }
    public string? RazorpayPaymentId { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;
    public DeliveryStatus DeliveryStatus { get; set; } = DeliveryStatus.Pending;
    public bool WhatsAppNotified { get; set; }
    public bool EmailNotified { get; set; }
    public int NotificationAttempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? SentAt { get; set; }
    public string? PdfFileName { get; set; }
}