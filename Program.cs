using System.Text;
using Azure.Identity;
using Azure.Storage.Blobs;
using FluentValidation;
using FluentValidation.AspNetCore;
using KundliSoftware.Data;
using KundliSoftware.DTOs;
using KundliSoftware.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;
var isProduction = builder.Environment.IsProduction();
var connectionString = configuration.GetConnectionString("Default");

if (isProduction)
{
    ValidateProductionConfiguration(configuration);
}

var signingKey = configuration["Jwt:SigningKey"]
    ?? throw new InvalidOperationException("Jwt:SigningKey is required.");
if (Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
}

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateOrderRequest>();
builder.Services.AddHttpClient("Razorpay", client => client.BaseAddress = new Uri("https://api.razorpay.com/"));
builder.Services.AddScoped<IRazorpayService, RazorpayService>();
builder.Services.AddHostedService<NotificationWorker>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<CustomerLoginCodeService>();
builder.Services.AddSingleton<SmtpEmailSender>();

var pdfStorageProvider = configuration["PdfStorage:Provider"] ?? "Local";
if (string.Equals(pdfStorageProvider, "AzureBlob", StringComparison.OrdinalIgnoreCase))
{
    var accountUrl = configuration["PdfStorage:AccountUrl"];
    if (!Uri.TryCreate(accountUrl, UriKind.Absolute, out var storageUri) || storageUri.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException("PdfStorage:AccountUrl must be an HTTPS storage account URL.");
    }

    builder.Services.AddSingleton(new BlobServiceClient(storageUri, new DefaultAzureCredential()));
    builder.Services.AddSingleton<IOrderPdfStorage, AzureBlobOrderPdfStorage>();
}
else if (string.Equals(pdfStorageProvider, "Local", StringComparison.OrdinalIgnoreCase))
{
    if (isProduction)
    {
        throw new InvalidOperationException("Production deployments must use Azure Blob PDF storage.");
    }

    builder.Services.AddSingleton<IOrderPdfStorage>(_ =>
        new LocalOrderPdfStorage(Path.Combine(builder.Environment.ContentRootPath, "PrivateFiles", "orders")));
}
else
{
    throw new InvalidOperationException("PdfStorage:Provider must be Local or AzureBlob.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddPolicy(
    "Angular",
    policy => policy
        .WithOrigins(configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("orders", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("login", limiter =>
    {
        limiter.PermitLimit = 5;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
    });
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var app = builder.Build();
app.UseExceptionHandler("/error");
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseCors("Angular");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();
app.Run();

static void ValidateProductionConfiguration(IConfiguration configuration)
{
    var requiredSettings = new[]
    {
        "ConnectionStrings:Default",
        "Jwt:SigningKey",
        "Admin:Username",
        "Admin:PasswordHash",
        "Razorpay:KeyId",
        "Razorpay:KeySecret",
        "Razorpay:WebhookSecret",
        "Smtp:Host",
        "Smtp:Port",
        "Smtp:Username",
        "Smtp:Password",
        "Smtp:From",
        "Smtp:OwnerEmail",
        "PdfStorage:AccountUrl",
        "PdfStorage:ContainerName",
    };
    var missingSettings = requiredSettings
        .Where(key => string.IsNullOrWhiteSpace(configuration[key]))
        .ToArray();
    if (missingSettings.Length > 0)
    {
        throw new InvalidOperationException(
            $"Missing required production settings: {string.Join(", ", missingSettings)}.");
    }

    var origins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
    if (origins.Length == 0 || origins.Any(origin =>
            !Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps))
    {
        throw new InvalidOperationException("Production Cors:Origins must contain HTTPS frontend origins.");
    }

    var signingKey = configuration["Jwt:SigningKey"]!;
    if (Encoding.UTF8.GetByteCount(signingKey) < 32)
    {
        throw new InvalidOperationException("Jwt:SigningKey must contain at least 32 bytes.");
    }

    if (!string.Equals(configuration["PdfStorage:Provider"], "AzureBlob", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException("Production deployments must use Azure Blob PDF storage.");
    }

    if (!int.TryParse(configuration["Smtp:Port"], out var smtpPort) || smtpPort is < 1 or > 65535)
    {
        throw new InvalidOperationException("Smtp:Port must be a valid TCP port.");
    }
}

public partial class Program { }
