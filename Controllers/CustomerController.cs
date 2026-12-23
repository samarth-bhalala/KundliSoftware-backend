using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using KundliSoftware.Data;
using KundliSoftware.DTOs;
using KundliSoftware.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace KundliSoftware.Controllers;
[ApiController, Route("api/customer")]
public sealed class CustomerController(
    AppDbContext db,
    IConfiguration config,
    IOrderPdfStorage pdfStorage,
    CustomerLoginCodeService loginCodes,
    SmtpEmailSender emailSender) : ControllerBase
{
    [EnableRateLimiting("login"), HttpPost("login")]
    public async Task<IActionResult> RequestLoginCode(CustomerLoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await db.Orders.AnyAsync(x => x.CustomerEmail == email, ct);
        if (exists)
        {
            var code = loginCodes.Issue(email);
            await emailSender.SendAsync(
                email,
                "Your Jyoti sign-in code",
                $"Your Jyoti verification code is {code}. It expires in 5 minutes and can only be used once.",
                ct);
        }

        return Ok(new CustomerLoginCodeResponse("If an order matches this email, a sign-in code has been sent."));
    }

    [EnableRateLimiting("login"), HttpPost("verify")]
    public async Task<IActionResult> VerifyLoginCode(VerifyCustomerLoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (!loginCodes.TryConsume(email, request.Code))
        {
            return Unauthorized("The verification code is invalid or expired.");
        }

        var exists = await db.Orders.AnyAsync(x => x.CustomerEmail == email, ct);
        if (!exists) return Unauthorized();

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]!));
        var token = new JwtSecurityToken(
            claims: [new Claim(ClaimTypes.Role, "Customer"), new Claim(ClaimTypes.Email, email)],
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token)));
    }

    [Authorize(Roles = "Customer"), HttpGet("orders")]
    public async Task<IActionResult> Orders(CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email)!;
        return Ok(await db.Orders.AsNoTracking().Where(x => x.CustomerEmail == email).OrderByDescending(x => x.CreatedAt).Select(x => new { x.PublicId, x.ProductId, x.Amount, PaymentStatus = x.PaymentStatus.ToString(), DeliveryStatus = x.DeliveryStatus.ToString(), x.PdfFileName, x.CreatedAt, x.PaidAt }).ToListAsync(ct));
    }

    [Authorize(Roles = "Customer"), HttpGet("orders/{publicId:guid}")]
    public async Task<IActionResult> Order(Guid publicId, CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email)!; var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == publicId && x.CustomerEmail == email, ct); if (order is null) return NotFound();
        return Ok(new { order.PublicId, order.Name, order.Gender, order.DateOfBirth, order.TimeOfBirth, order.BirthCity, order.BirthState, order.BirthCountry, order.Amount, PaymentStatus = order.PaymentStatus.ToString(), DeliveryStatus = order.DeliveryStatus.ToString(), HasPdf = order.PdfFileName is not null, order.CreatedAt, order.PaidAt, order.SentAt });
    }

    [Authorize(Roles = "Customer"), HttpGet("orders/{publicId:guid}/pdf")]
    public async Task<IActionResult> Pdf(Guid publicId, CancellationToken ct)
    {
        var email = User.FindFirstValue(ClaimTypes.Email)!; var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.PublicId == publicId && x.CustomerEmail == email && x.PaymentStatus == Models.PaymentStatus.Paid, ct); if (order?.PdfFileName is null) return NotFound();
        var pdf = await pdfStorage.OpenReadAsync(order.PublicId, ct);
        if (pdf is null) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        return File(pdf, "application/pdf", $"kundli-{order.PublicId:N}.pdf");
    }
}