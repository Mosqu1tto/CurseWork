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

// Seed initial data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    EgfssQueue.WebApi.DbSeeder.Seed(context);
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
