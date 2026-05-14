using EgfssQueue.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EgfssQueue.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AdminController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Dashboard statistics
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats([FromQuery] int? branchId)
    {
        var query = _context.Appointments.AsQueryable();
        if (branchId.HasValue)
            query = query.Where(a => a.BranchId == branchId.Value);

        var today = DateTime.SpecifyKind(DateTime.Today, DateTimeKind.Utc);
        var tomorrow = today.AddDays(1);
        var weekStart = today.AddDays(-(int)today.DayOfWeek + 1);
        var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var totalToday = await query.CountAsync(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow);
        var completedToday = await query.CountAsync(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow && a.Status == "Completed");
        var cancelledToday = await query.CountAsync(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow && a.Status == "Cancelled");
        var pendingToday = await query.CountAsync(a => a.AppointmentDate >= today && a.AppointmentDate < tomorrow && a.Status == "Pending");
        var totalWeek = await query.CountAsync(a => a.AppointmentDate >= weekStart && a.AppointmentDate < tomorrow);
        var totalMonth = await query.CountAsync(a => a.AppointmentDate >= monthStart && a.AppointmentDate < tomorrow);
        var totalAll = await query.CountAsync();

        // Per-branch stats
        var branchStats = await _context.Appointments
            .GroupBy(a => new { a.BranchId, a.Branch.Name })
            .Select(g => new
            {
                BranchId = g.Key.BranchId,
                BranchName = g.Key.Name,
                Total = g.Count(),
                Pending = g.Count(a => a.Status == "Pending"),
                Completed = g.Count(a => a.Status == "Completed")
            })
            .ToListAsync();

        // Per-service stats
        var serviceStats = await _context.Appointments
            .GroupBy(a => new { a.ServiceId, a.Service.Name })
            .Select(g => new
            {
                ServiceName = g.Key.Name,
                Total = g.Count()
            })
            .OrderByDescending(x => x.Total)
            .Take(10)
            .ToListAsync();

        return Ok(new
        {
            today = new { total = totalToday, completed = completedToday, cancelled = cancelledToday, pending = pendingToday },
            week = totalWeek,
            month = totalMonth,
            total = totalAll,
            branchStats,
            serviceStats
        });
    }

    // Get appointments for a specific branch and date
    [HttpGet("appointments")]
    public async Task<IActionResult> GetAppointments([FromQuery] int? branchId, [FromQuery] string? date, [FromQuery] string? status)
    {
        var query = _context.Appointments
            .Include(a => a.User)
            .Include(a => a.Service)
            .Include(a => a.Branch)
            .AsQueryable();

        if (branchId.HasValue)
            query = query.Where(a => a.BranchId == branchId.Value);

        if (!string.IsNullOrEmpty(date) && DateTime.TryParse(date, out var parsedDate))
        {
            var dayStart = DateTime.SpecifyKind(parsedDate.Date, DateTimeKind.Utc);
            var dayEnd = dayStart.AddDays(1);
            query = query.Where(a => a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd);
        }

        if (!string.IsNullOrEmpty(status))
            query = query.Where(a => a.Status == status);

        var appointments = await query
            .OrderBy(a => a.AppointmentDate)
            .ThenBy(a => a.AppointmentTime)
            .Select(a => new
            {
                a.Id,
                a.TicketNumber,
                Date = a.AppointmentDate.ToString("yyyy-MM-dd"),
                Time = a.AppointmentTime.ToString(@"hh\:mm"),
                a.Status,
                UserName = a.User.FullName,
                UserPhone = a.User.PhoneNumber,
                ServiceName = a.Service.Name,
                BranchName = a.Branch.Name
            })
            .ToListAsync();

        return Ok(appointments);
    }

    // Update appointment status
    [HttpPut("appointments/{id}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null) return NotFound();

        appointment.Status = dto.Status;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Статус обновлён", appointment.TicketNumber, appointment.Status });
    }
}

public class UpdateStatusDto
{
    public string Status { get; set; } = string.Empty;
}
