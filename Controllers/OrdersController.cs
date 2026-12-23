using KundliSoftware.Data;
using KundliSoftware.DTOs;
using KundliSoftware.Models;
using KundliSoftware.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;

namespace KundliSoftware.Controllers;
[ApiController, Route("api/orders")]
public sealed class OrdersController(AppDbContext db, IRazorpayService razorpay, IConfiguration config) : ControllerBase
{
    [EnableRateLimiting("orders"), HttpPost]
    public async Task<ActionResult<CreateOrderResponse>> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.ProductId && x.IsActive, ct);
        if (product is null) return BadRequest("The selected product is unavailable.");
        var amount = product.PricePaise;
        var razorpayId = await razorpay.CreateOrderAsync(amount, ct);
        var order = new Order { ProductId=product.Id, Name=request.Name.Trim(), Gender=request.Gender.Trim(), DateOfBirth=request.DateOfBirth, TimeOfBirth=request.TimeOfBirth, BirthCity=request.BirthCity.Trim(), BirthState=request.BirthState.Trim(), BirthCountry=request.BirthCountry.Trim(), CustomerWhatsApp=request.CustomerWhatsApp.Trim(), CustomerEmail=request.CustomerEmail.Trim().ToLowerInvariant(), ConsentGiven=request.ConsentGiven, Amount=amount, RazorpayOrderId=razorpayId };
        db.Orders.Add(order); await db.SaveChangesAsync(ct);
        return Ok(new CreateOrderResponse(order.PublicId, razorpayId, config["Razorpay:KeyId"]!, amount, "INR"));
    }
    [HttpGet("{publicId:guid}/status")]
    public async Task<ActionResult<OrderStatusResponse>> Status(Guid publicId, CancellationToken ct) { var o=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.PublicId==publicId,ct); return o is null ? NotFound() : Ok(new OrderStatusResponse(o.PaymentStatus.ToString())); }

    [EnableRateLimiting("orders"), HttpPost("verify")]
    public async Task<ActionResult<OrderStatusResponse>> VerifyPayment(VerifyPaymentRequest request, CancellationToken ct)
    {
        var secret = config["Razorpay:KeySecret"];
        if (string.IsNullOrWhiteSpace(secret)) return StatusCode(StatusCodes.Status503ServiceUnavailable, "Payment verification is not configured.");
        var signedPayload = $"{request.RazorpayOrderId}|{request.RazorpayPaymentId}";
        if (!RazorpayService.VerifySignature(signedPayload, request.RazorpaySignature, secret)) return Unauthorized();

        var order = await db.Orders.SingleOrDefaultAsync(x => x.RazorpayOrderId == request.RazorpayOrderId, ct);
        if (order is null) return NotFound();
        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            return order.RazorpayPaymentId == request.RazorpayPaymentId
                ? Ok(new OrderStatusResponse(order.PaymentStatus.ToString()))
                : Conflict("A different payment has already been recorded for this order.");
        }

        order.PaymentStatus = PaymentStatus.Paid;
        order.RazorpayPaymentId = request.RazorpayPaymentId;
        order.PaidAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        return Ok(new OrderStatusResponse(order.PaymentStatus.ToString()));
    }
}

[ApiController, Route("api/webhooks")]
public sealed class WebhooksController(AppDbContext db, IConfiguration config, ILogger<WebhooksController> log) : ControllerBase
{
    [HttpPost("razorpay")]
    public async Task<IActionResult> Razorpay(CancellationToken ct)
    {
        Request.EnableBuffering(); using var reader = new StreamReader(Request.Body); var raw = await reader.ReadToEndAsync(ct); var sig=Request.Headers["X-Razorpay-Signature"].ToString(); var secret=config["Razorpay:WebhookSecret"];
        if (string.IsNullOrWhiteSpace(secret) || !RazorpayService.VerifySignature(raw,sig,secret)) return Unauthorized();
        using var doc=System.Text.Json.JsonDocument.Parse(raw); if (doc.RootElement.GetProperty("event").GetString() != "order.paid") return Ok();
        var p=doc.RootElement.GetProperty("payload"); var entity=p.GetProperty("payment").GetProperty("entity"); var orderId=entity.GetProperty("order_id").GetString(); var paymentId=entity.GetProperty("id").GetString();
        var order=await db.Orders.SingleOrDefaultAsync(x=>x.RazorpayOrderId==orderId,ct); if(order is null) return NotFound();
        if(order.PaymentStatus != PaymentStatus.Paid) { order.PaymentStatus=PaymentStatus.Paid; order.RazorpayPaymentId=paymentId; order.PaidAt=DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); log.LogInformation("Payment confirmed for order {OrderId}.", order.PublicId); }
        return Ok();
    }
}