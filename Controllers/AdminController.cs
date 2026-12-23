using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using KundliSoftware.Data;
using KundliSoftware.DTOs;
using KundliSoftware.Models;
using KundliSoftware.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;

namespace KundliSoftware.Controllers;
[ApiController, Route("api/admin")]
public sealed class AdminController(AppDbContext db, IConfiguration config, IOrderPdfStorage pdfStorage) : ControllerBase
{
    [EnableRateLimiting("login"), HttpPost("login")]
    public IActionResult Login(LoginRequest request)
    {
        var username = config["Admin:Username"];
        var hash = config["Admin:PasswordHash"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(hash))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Admin login is not configured.");
        if (!string.Equals(request.Username, username, StringComparison.Ordinal)) return Unauthorized();
        PasswordVerificationResult verification;
        try
        {
            verification = new PasswordHasher<object>().VerifyHashedPassword(new object(), hash, request.Password);
        }
        catch (FormatException)
        {
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Admin password configuration is invalid.");
        }
        if (verification == PasswordVerificationResult.Failed) return Unauthorized();
        var key=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]!)); var creds=new SigningCredentials(key,SecurityAlgorithms.HmacSha256); var token=new JwtSecurityToken(claims:new[]{new Claim(ClaimTypes.Role,"Admin")},expires:DateTime.UtcNow.AddHours(8),signingCredentials:creds); return Ok(new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token)));
    }
    [Authorize(Roles="Admin"), HttpPut("orders/{id:int}/pdf")]
    [RequestSizeLimit(20_000_000)]
    public async Task<IActionResult> UploadPdf(int id, IFormFile pdf, CancellationToken ct)
    {
        if (pdf is null || pdf.Length == 0 || !string.Equals(pdf.ContentType, "application/pdf", StringComparison.OrdinalIgnoreCase)) return BadRequest("A PDF file is required.");
        var order = await db.Orders.FindAsync([id], ct); if (order is null) return NotFound();
        await using var input = pdf.OpenReadStream(); var header = new byte[5]; if (await input.ReadAsync(header, ct) != 5 || System.Text.Encoding.ASCII.GetString(header) != "%PDF-") return BadRequest("The uploaded file is not a valid PDF.");
        await pdfStorage.SaveAsync(order.PublicId, input, ct);
        order.PdfFileName = $"{order.PublicId:N}.pdf"; order.DeliveryStatus = DeliveryStatus.Sent; order.SentAt = DateTimeOffset.UtcNow; await db.SaveChangesAsync(ct); return NoContent();
    }
    [Authorize(Roles = "Admin"), HttpDelete("orders/{id:int}/pdf")]
    public async Task<IActionResult> DeletePdf(int id, CancellationToken ct)
    {
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null) return NotFound();
        await pdfStorage.DeleteAsync(order.PublicId, ct);
        order.PdfFileName = null;
        order.DeliveryStatus = DeliveryStatus.Pending;
        order.SentAt = null;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
    [Authorize(Roles="Admin"), HttpGet("orders")]
    public async Task<IActionResult> Orders([FromQuery] DeliveryStatus? deliveryStatus, [FromQuery] int page=1, [FromQuery] int pageSize=20, CancellationToken ct=default)
    {
        page=Math.Max(1,page); pageSize=Math.Clamp(pageSize,1,100); var q=db.Orders.AsNoTracking(); if(deliveryStatus.HasValue) q=q.Where(x=>x.DeliveryStatus==deliveryStatus); var result=await q.OrderByDescending(x=>x.CreatedAt).Skip((page-1)*pageSize).Take(pageSize).Select(x=>new AdminOrderResponse(x.Id,x.PublicId,x.ProductId,x.Name,x.Gender,x.DateOfBirth,x.TimeOfBirth,x.BirthCity,x.BirthState,x.BirthCountry,x.CustomerWhatsApp,x.CustomerEmail,x.Amount,x.RazorpayPaymentId,x.PaymentStatus.ToString(),x.DeliveryStatus.ToString(),x.PdfFileName != null,x.CreatedAt,x.PaidAt)).ToListAsync(ct); return Ok(result);
    }
    [Authorize(Roles="Admin"), HttpPatch("orders/{id:int}/sent")]
    public async Task<IActionResult> Sent(int id, CancellationToken ct) { var o=await db.Orders.FindAsync([id],ct); if(o is null || o.PaymentStatus!=PaymentStatus.Paid) return NotFound(); o.DeliveryStatus=DeliveryStatus.Sent;o.SentAt=DateTimeOffset.UtcNow;await db.SaveChangesAsync(ct);return NoContent(); }
}