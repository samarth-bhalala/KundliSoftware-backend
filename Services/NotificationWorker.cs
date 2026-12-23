using KundliSoftware.Data;
using KundliSoftware.Models;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;

namespace KundliSoftware.Services;
public sealed class NotificationWorker(IServiceScopeFactory scopes, IHttpClientFactory http, IConfiguration config, ILogger<NotificationWorker> log, SmtpEmailSender emailSender) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessAsync(stoppingToken); } catch (Exception ex) { log.LogError(ex, "Notification processing failed."); }
            await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
        }
    }
    private async Task ProcessAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var orders = await db.Orders.Where(o => o.PaymentStatus == PaymentStatus.Paid && o.NotificationAttempts < 5 && (!o.WhatsAppNotified || !o.EmailNotified)).Take(20).ToListAsync(ct);
        foreach (var order in orders)
        {
            order.NotificationAttempts++;
            if (!order.WhatsAppNotified) try { await SendWhatsApp(order, ct); order.WhatsAppNotified = true; } catch (Exception e) { log.LogError(e, "WhatsApp notification failed for an order."); }
            if (!order.EmailNotified) try { await SendEmail(order, ct); order.EmailNotified = true; } catch (Exception e) { log.LogError(e, "Email notification failed for an order."); }
            await db.SaveChangesAsync(ct);
        }
    }
    private async Task SendWhatsApp(Order o, CancellationToken ct)
    {
        var token = config["WhatsApp:AccessToken"] ?? throw new InvalidOperationException("WhatsApp is not configured.");
        var phoneId = config["WhatsApp:PhoneNumberId"] ?? throw new InvalidOperationException("WhatsApp is not configured.");
        var body = new { messaging_product = "whatsapp", to = config["WhatsApp:OwnerNumber"], type = "template", template = new { name = "new_kundli_order", language = new { code = config["WhatsApp:TemplateLanguage"] ?? "en_US" }, components = new[] { new { type = "body", parameters = new[] { new { type = "text", text = o.PublicId.ToString() }, new { type = "text", text = o.Name }, new { type = "text", text = o.Gender }, new { type = "text", text = o.DateOfBirth.ToString("yyyy-MM-dd") }, new { type = "text", text = o.TimeOfBirth.ToString("HH:mm") }, new { type = "text", text = $"{o.BirthCity}, {o.BirthState}, {o.BirthCountry}" }, new { type = "text", text = o.CustomerWhatsApp } } } } } };
        var request = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/v20.0/{phoneId}/messages") { Content = JsonContent.Create(body) }; request.Headers.Authorization = new("Bearer", token); (await http.CreateClient().SendAsync(request, ct)).EnsureSuccessStatusCode();
    }
    private async Task SendEmail(Order o, CancellationToken ct)
    {
        var ownerEmail = config["Smtp:OwnerEmail"] ?? throw new InvalidOperationException("Smtp:OwnerEmail is required.");
        var body = $"Order: {o.PublicId}\nName: {o.Name}\nGender: {o.Gender}\nDOB: {o.DateOfBirth}\nTime: {o.TimeOfBirth}\nPlace: {o.BirthCity}, {o.BirthState}, {o.BirthCountry}\nWhatsApp: {o.CustomerWhatsApp}\nEmail: {o.CustomerEmail}\nAmount: {o.Amount} paise";
        await emailSender.SendAsync(ownerEmail, $"New Kundli order {o.PublicId}", body, ct);
    }
}