using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EgfssQueue.Domain.Entities;
using EgfssQueue.Infrastructure.Data;
using EgfssQueue.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EgfssQueue.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;
    private readonly EmailService _emailService;

    public AuthController(ApplicationDbContext context, IConfiguration config, IMemoryCache cache, EmailService emailService)
    {
        _context = context;
        _config = config;
        _cache = cache;
        _emailService = emailService;
    }

    [HttpPost("send-code")]
    public async Task<IActionResult> SendCode([FromBody] SendCodeDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
            return BadRequest(new { message = "Пользователь с таким Email уже существует" });

        var code = new Random().Next(1000, 10000).ToString();
        _cache.Set($"verification_{email}", code, TimeSpan.FromMinutes(5));

        try
        {
            await _emailService.SendVerificationCodeAsync(dto.Email, code);
            return Ok(new { message = "Код отправлен на почту" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при отправке письма", details = ex.Message });
        }
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var submittedCode = dto.VerificationCode.Trim();

        if (!System.Text.RegularExpressions.Regex.IsMatch(dto.FullName.Trim(), @"^[А-Яа-яЁёA-Za-z]{2,}(?:[-'\s][А-Яа-яЁёA-Za-z]{2,})+$"))
            return BadRequest(new { message = "Некорректное ФИО. Укажите Фамилию и Имя (минимум два слова, только буквы)." });

        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == email))
            return BadRequest(new { message = "Пользователь с таким Email уже существует" });

        var pwd = dto.Password;
        if (pwd.Length < 6 || 
            !System.Text.RegularExpressions.Regex.IsMatch(pwd, @"[0-9]") || 
            System.Text.RegularExpressions.Regex.IsMatch(pwd, @"(.)\1{2,}"))
        {
            return BadRequest(new { message = "Пароль не соответствует требованиям безопасности (минимум 6 символов, минимум 1 цифра, без 3 одинаковых символов подряд)." });
        }

        if (!_cache.TryGetValue($"verification_{email}", out string? savedCode) || savedCode != submittedCode)
            return BadRequest(new { message = "Неверный или истекший код подтверждения" });

        var user = new User
        {
            FullName = dto.FullName,
            Email = dto.Email,
            PhoneNumber = dto.Phone,
            PasswordHash = HashPassword(dto.Password),
            Role = "Citizen"
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        
        _cache.Remove($"verification_{email}");

        var token = GenerateToken(user);
        return Ok(new { token, user = MapUser(user) });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        if (user == null || !VerifyPassword(dto.Password, user.PasswordHash))
            return Unauthorized(new { message = "Неверный Email или пароль" });

        var token = GenerateToken(user);
        return Ok(new { token, user = MapUser(user) });
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var userId = GetUserIdFromToken();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound();

        return Ok(MapUser(user));
    }

    private string GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private int? GetUserIdFromToken()
    {
        var authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
            return null;

        try
        {
            var token = authHeader["Bearer ".Length..];
            var handler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_config["Jwt:Key"]!);

            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _config["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = _config["Jwt:Audience"],
                ValidateLifetime = true
            }, out _);

            var jwtToken = handler.ReadJwtToken(token);
            var userIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.NameIdentifier);
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : null;
        }
        catch { return null; }
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var userId = GetUserIdFromToken();
        if (userId == null) return Unauthorized();

        var user = await _context.Users.Include(u => u.Branch).FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound();

        if (!System.Text.RegularExpressions.Regex.IsMatch(dto.FullName.Trim(), @"^[А-Яа-яЁёA-Za-z]{2,}(?:[-'\s][А-Яа-яЁёA-Za-z]{2,})+$"))
            return BadRequest(new { message = "Некорректное ФИО. Укажите Фамилию и Имя (минимум два слова, только буквы)." });

        var phoneDigits = new string(dto.Phone.Where(char.IsDigit).ToArray());
        if (phoneDigits.Length != 8)
            return BadRequest(new { message = "Некорректный номер телефона." });

        user.FullName = dto.FullName.Trim();
        user.PhoneNumber = dto.Phone.Trim();

        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            var pwd = dto.Password;
            if (pwd.Length < 6 || 
                !System.Text.RegularExpressions.Regex.IsMatch(pwd, @"[0-9]") || 
                System.Text.RegularExpressions.Regex.IsMatch(pwd, @"(.)\1{2,}"))
            {
                return BadRequest(new { message = "Пароль не соответствует требованиям безопасности (минимум 6 символов, минимум 1 цифра, без 3 одинаковых символов подряд)." });
            }
            user.PasswordHash = HashPassword(pwd);
        }

        await _context.SaveChangesAsync();
        
        var token = GenerateToken(user);
        return Ok(new { token, user = MapUser(user) });
    }

    private static string HashPassword(string password)
    {
        using var sha256 = SHA256.Create();
        var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
        return Convert.ToBase64String(bytes);
    }

    private static bool VerifyPassword(string password, string hash)
    {
        return HashPassword(password) == hash;
    }

    private static object MapUser(User user) => new
    {
        user.Id,
        user.FullName,
        user.Email,
        user.PhoneNumber,
        user.Role,
        BranchName = user.Branch?.Name
    };
}

public class SendCodeDto
{
    public string Email { get; set; } = string.Empty;
}

public class UpdateProfileDto
{
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Password { get; set; }
}

public class RegisterDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string VerificationCode { get; set; } = string.Empty;
}

public class LoginDto
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
