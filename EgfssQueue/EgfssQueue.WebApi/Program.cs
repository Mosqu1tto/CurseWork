using EgfssQueue.Infrastructure.Data;
using EgfssQueue.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddMemoryCache();
builder.Services.AddOpenApi();

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("BookingLimiter", opt =>
    {
        opt.Window = TimeSpan.FromMinutes(1);
        opt.PermitLimit = 8;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 0;
    });
    options.RejectionStatusCode = 429;
});

// Register PDF service
builder.Services.AddSingleton<PdfTicketService>();

// Register Email service (optional — won't crash if SMTP is not configured)
var emailSection = builder.Configuration.GetSection("Email");
if (emailSection.Exists() && !string.IsNullOrEmpty(emailSection["SmtpHost"]))
{
    builder.Services.AddSingleton(new EmailService(
        emailSection["SmtpHost"]!,
        int.Parse(emailSection["SmtpPort"] ?? "587"),
        emailSection["From"]!,
        emailSection["FromName"] ?? "ЕГФСС ПМР",
        emailSection["Password"]!
    ));
}

// CORS for Vue.js frontend
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// Seed initial data (with retry — postgres may not be ready immediately in Docker)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger  = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    const int maxRetries = 10;
    for (int attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            EgfssQueue.WebApi.DbSeeder.Seed(context);
            logger.LogInformation("Database seeded successfully.");
            break;
        }
        catch (Exception ex) when (attempt < maxRetries)
        {
            logger.LogWarning("DB not ready (attempt {Attempt}/{Max}): {Message}. Retrying in 3s...",
                attempt, maxRetries, ex.Message);
            Thread.Sleep(3000);
        }
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseRateLimiter();
app.MapControllers();

app.Run();
