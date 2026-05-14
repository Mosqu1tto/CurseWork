using EgfssQueue.Domain.Entities;
using EgfssQueue.Infrastructure.Data;
using EgfssQueue.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EgfssQueue.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AppointmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly PdfTicketService _pdfService;
    private readonly EmailService? _emailService;

    public AppointmentsController(ApplicationDbContext context, PdfTicketService pdfService, EmailService? emailService = null)
    {
        _context = context;
        _pdfService = pdfService;
        _emailService = emailService;
    }

    // ─── GET /api/appointments/calendar-info?date=YYYY-MM-DD ──────────────
    /// <summary>
    /// Возвращает информацию о рабочем дне: выходной/сокращённый, часы работы, обед.
    /// </summary>
    [HttpGet("calendar-info")]
    public IActionResult GetCalendarInfo([FromQuery] string date)
    {
        if (!DateOnly.TryParse(date, out var parsedDate))
            return BadRequest("Invalid date format");

        return Ok(WorkingCalendar2026.GetDayInfo(parsedDate));
    }

    // ─── GET /api/appointments/month-status?branchId=&year=&month= ───────
    /// <summary>
    /// Возвращает статус каждого дня месяца: выходной/сокращённый/занят/свободен.
    /// Используется для отрисовки интерактивного календаря на фронтенде.
    /// </summary>
    [HttpGet("month-status")]
    public async Task<IActionResult> GetMonthStatus([FromQuery] int branchId, [FromQuery] int year, [FromQuery] int month)
    {
        if (year < 2020 || year > 2030 || month < 1 || month > 12)
            return BadRequest("Invalid year/month");

        var monthStart = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthEnd   = monthStart.AddMonths(1);

        // Все брони за месяц одним запросом
        var bookedByDay = await _context.Appointments
            .Where(a => a.BranchId == branchId
                     && a.AppointmentDate >= monthStart
                     && a.AppointmentDate <  monthEnd
                     && a.Status != "Cancelled")
            .GroupBy(a => a.AppointmentDate)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Date, x => x.Count);

        var daysInMonth = DateTime.DaysInMonth(year, month);
        var result = new List<object>(daysInMonth);

        for (int d = 1; d <= daysInMonth; d++)
        {
            var date       = new DateOnly(year, month, d);
            var isHoliday  = WorkingCalendar2026.IsHoliday(date);
            var isShort    = WorkingCalendar2026.IsShortenedDay(date);
            var totalSlots = WorkingCalendar2026.GetSlots(date).Count;
            var dayDt      = new DateTime(year, month, d, 0, 0, 0, DateTimeKind.Utc);
            var booked     = bookedByDay.TryGetValue(dayDt, out var cnt) ? cnt : 0;

            result.Add(new
            {
                day        = d,
                isHoliday,
                isShortened = isShort,
                totalSlots,
                bookedSlots = booked,
                isFull      = !isHoliday && totalSlots > 0 && booked >= totalSlots
            });
        }

        return Ok(result);
    }

    // ─── GET /api/appointments/slots?branchId=&date= ──────────────────────
    [HttpGet("slots")]
    public async Task<IActionResult> GetAvailableSlots([FromQuery] int branchId, [FromQuery] string date)
    {
        if (!DateOnly.TryParse(date, out var parsedDate))
            return BadRequest("Invalid date format");

        // Нерабочий день — слотов нет
        if (WorkingCalendar2026.IsHoliday(parsedDate))
            return Ok(new { slots = new List<string>(), isHoliday = true });

        var allSlots = WorkingCalendar2026.GetSlots(parsedDate);

        var dayStart = new DateTime(parsedDate.Year, parsedDate.Month, parsedDate.Day, 0, 0, 0, DateTimeKind.Utc);
        var dayEnd   = dayStart.AddDays(1);

        var bookedSlots = await _context.Appointments
            .Where(a => a.BranchId == branchId
                     && a.AppointmentDate >= dayStart
                     && a.AppointmentDate <  dayEnd
                     && a.Status != "Cancelled")
            .Select(a => a.AppointmentTime)
            .ToListAsync();

        var available = allSlots
            .Where(s => !bookedSlots.Contains(s))
            .Select(s => s.ToString(@"hh\:mm"))
            .ToList();

        return Ok(new
        {
            slots       = available,
            isHoliday   = false,
            isShortened = WorkingCalendar2026.IsShortenedDay(parsedDate),
            workStart   = WorkingCalendar2026.WorkStart.ToString(@"hh\:mm"),
            workEnd     = WorkingCalendar2026.GetWorkEnd(parsedDate).ToString(@"hh\:mm"),
            lastSlot    = WorkingCalendar2026.GetLastSlot(parsedDate).ToString(@"hh\:mm"),
            lunchStart  = WorkingCalendar2026.LunchStart.ToString(@"hh\:mm"),
            lunchEnd    = WorkingCalendar2026.LunchEnd.ToString(@"hh\:mm")
        });
    }

    // ─── POST /api/appointments ────────────────────────────────────────────
    [HttpPost]
    [EnableRateLimiting("BookingLimiter")]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentDto dto)
    {
        if (!DateOnly.TryParse(dto.Date, out var parsedDate))
            return BadRequest(new { message = "Неверный формат даты" });

        // Нельзя записаться на выходной / праздник
        if (WorkingCalendar2026.IsHoliday(parsedDate))
            return BadRequest(new { message = "Выбранная дата является нерабочим днём. Пожалуйста, выберите рабочий день." });

        // Find or create user
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);
        
        // --- SPAM PREVENTION: Limit active bookings per email ---
        var activeBookingsCount = await _context.Appointments
            .Where(a => a.User.Email == dto.Email 
                     && a.AppointmentDate >= DateTime.UtcNow.Date
                     && a.Status != "Cancelled")
            .CountAsync();

        if (activeBookingsCount >= 4)
            return BadRequest(new { message = "Вы достигли лимита активных записей (максимум 4). Пожалуйста, дождитесь своей очереди или отмените предыдущую запись в личном кабинете." });

        // --- SPAM PREVENTION: Limit active bookings per specific service ---
        var serviceBookingsCount = await _context.Appointments
            .Where(a => a.User.Email == dto.Email 
                     && a.ServiceId == dto.ServiceId
                     && a.AppointmentDate >= DateTime.UtcNow.Date
                     && a.Status != "Cancelled")
            .CountAsync();

        if (serviceBookingsCount >= 1)
            return BadRequest(new { message = "У вас уже есть активная запись на данную услугу. Вы не можете записаться на одну и ту же услугу дважды." });

        if (user == null)
        {
            user = new User
            {
                FullName     = dto.FullName,
                Email        = dto.Email,
                PhoneNumber  = dto.Phone,
                PasswordHash = "GUEST",
                Role         = "Citizen"
            };
            _context.Users.Add(user);
            await _context.SaveChangesAsync();
        }

        // Получаем допустимые слоты по рабочему календарю
        var allSlots = WorkingCalendar2026.GetSlots(parsedDate);

        var dayStart = new DateTime(parsedDate.Year, parsedDate.Month, parsedDate.Day, 0, 0, 0, DateTimeKind.Utc);
        var dayEnd   = dayStart.AddDays(1);

        var bookedSlots = await _context.Appointments
            .Where(a => a.BranchId == dto.BranchId
                     && a.AppointmentDate >= dayStart
                     && a.AppointmentDate <  dayEnd
                     && a.Status != "Cancelled")
            .Select(a => a.AppointmentTime)
            .ToListAsync();

        var assignedTime = allSlots.FirstOrDefault(s => !bookedSlots.Contains(s));
        if (assignedTime == default && bookedSlots.Count >= allSlots.Count)
            return BadRequest(new { message = "На выбранную дату нет свободного времени. Выберите другой день." });

        var ticketNumber = $"T-{Random.Shared.Next(1000, 9999)}";

        var appointment = new Appointment
        {
            TicketNumber    = ticketNumber,
            AppointmentDate = dayStart,
            AppointmentTime = assignedTime,
            Status          = "Pending",
            UserId          = user.Id,
            BranchId        = dto.BranchId,
            ServiceId       = dto.ServiceId,
            AdditionalInfo  = "Запись через веб-портал"
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Load related data for PDF & email
        var service = await _context.Services.FindAsync(dto.ServiceId);
        var branch  = await _context.Branches.FindAsync(dto.BranchId);

        // Generate PDF
        byte[]? pdfBytes = null;
        if (service != null && branch != null)
            pdfBytes = _pdfService.GenerateTicket(appointment, user, service, branch);

        // Send email
        if (_emailService != null && !string.IsNullOrEmpty(dto.Email) && pdfBytes != null && service != null && branch != null)
        {
            _ = _emailService.SendTicketEmailAsync(
                dto.Email, user.FullName, ticketNumber,
                service.Name,
                appointment.AppointmentDate.ToString("dd.MM.yyyy"),
                appointment.AppointmentTime.ToString(@"hh\:mm"),
                branch.Name, pdfBytes);
        }

        return Ok(new
        {
            TicketNumber = ticketNumber,
            Date         = appointment.AppointmentDate.ToString("yyyy-MM-dd"),
            Time         = appointment.AppointmentTime.ToString(@"hh\:mm"),
            IsShortened  = WorkingCalendar2026.IsShortenedDay(parsedDate),
            WorkEnd      = WorkingCalendar2026.GetWorkEnd(parsedDate).ToString(@"hh\:mm"),
            HasPdf       = pdfBytes != null
        });
    }

    // ─── GET /api/appointments/{id}/pdf ───────────────────────────────────
    [HttpGet("{id}/pdf")]
    public async Task<IActionResult> DownloadPdf(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.User)
            .Include(a => a.Service)
            .Include(a => a.Branch)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();

        var pdfBytes = _pdfService.GenerateTicket(appointment, appointment.User, appointment.Service, appointment.Branch);
        return File(pdfBytes, "application/pdf", $"Талон_{appointment.TicketNumber}.pdf");
    }

    // ─── GET /api/appointments/my?email= ──────────────────────────────────
    [HttpGet("my")]
    public async Task<IActionResult> GetMyAppointments([FromQuery] string email)
    {
        var appointments = await _context.Appointments
            .Include(a => a.Service)
            .Include(a => a.Branch)
            .Where(a => a.User.Email == email)
            .OrderByDescending(a => a.AppointmentDate)
            .Select(a => new
            {
                a.Id,
                a.TicketNumber,
                Date          = a.AppointmentDate.ToString("yyyy-MM-dd"),
                Time          = a.AppointmentTime.ToString(@"hh\:mm"),
                a.Status,
                ServiceName   = a.Service.Name,
                BranchName    = a.Branch.Name,
                BranchAddress = a.Branch.Address
            })
            .ToListAsync();

        return Ok(appointments);
    }

    // ─── PUT /api/appointments/{id}/cancel ────────────────────────────────
    [HttpPut("{id}/cancel")]
    public async Task<IActionResult> CancelAppointment(int id)
    {
        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null) return NotFound();

        appointment.Status = "Cancelled";
        await _context.SaveChangesAsync();

        return Ok(new { message = "Запись отменена" });
    }
}

public class CreateAppointmentDto
{
    public int    BranchId  { get; set; }
    public int    ServiceId { get; set; }
    public string Date      { get; set; } = string.Empty;
    public string Time      { get; set; } = string.Empty;
    public string FullName  { get; set; } = string.Empty;
    public string Email     { get; set; } = string.Empty;
    public string Phone     { get; set; } = string.Empty;
}
