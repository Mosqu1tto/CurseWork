namespace EgfssQueue.Infrastructure.Services;

/// <summary>
/// Рабочий календарь ЕГФСС ПМР на 2026 год (5-дневная рабочая неделя).
/// Красные даты — нерабочие дни. Звёздочка (*) — сокращённый день на 1 час.
/// Рабочие часы: 09:00–18:00, обед 12:00–13:00.
/// Сокращённый день: 09:00–17:00, обед 12:00–13:00.
/// Последний слот для записи: за 30 минут до конца рабочего дня.
/// </summary>
public static class WorkingCalendar2026
{
    // ─── Нерабочие будние дни (красные даты Пн–Пт) ───────────────────────
    private static readonly HashSet<DateOnly> Holidays = new()
    {
        new DateOnly(2026, 1,  1),  // Новый год
        new DateOnly(2026, 1,  2),  // Новогодние каникулы
        new DateOnly(2026, 1,  7),  // Рождество Христово
        new DateOnly(2026, 2, 23),  // День защитника Отечества
        new DateOnly(2026, 4, 13),  // Пасхальный понедельник
        new DateOnly(2026, 4, 20),  // Праздничный день
        new DateOnly(2026, 5,  1),  // День международной солидарности трудящихся
        new DateOnly(2026, 9,  2),  // Праздничный день
    };

    // ─── Сокращённые дни (отмечены * в календаре) ─────────────────────────
    private static readonly HashSet<DateOnly> ShortenedDays = new()
    {
        new DateOnly(2026, 4, 30),  // Предпраздничный день (перед 1 мая)
        new DateOnly(2026, 5,  8),  // Предпраздничный день (перед 9 мая)
        new DateOnly(2026, 9,  1),  // День знаний (сокращённый)
        new DateOnly(2026, 11, 6),  // Предпраздничный день (перед 7 ноября)
        new DateOnly(2026, 12, 31), // Новогодний канун
    };

    // ─── Константы ────────────────────────────────────────────────────────
    public static readonly TimeSpan WorkStart    = new(8,  0, 0);
    public static readonly TimeSpan NormalEnd    = new(17, 0, 0);
    public static readonly TimeSpan ShortenedEnd = new(16, 0, 0);
    public static readonly TimeSpan LunchStart   = new(12, 0, 0);
    public static readonly TimeSpan LunchEnd     = new(13, 0, 0);

    // ─── Методы ───────────────────────────────────────────────────────────

    /// <summary>Является ли дата нерабочей (выходной, праздник или суббота/воскресенье).</summary>
    public static bool IsHoliday(DateOnly date)
    {
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return true;
        return Holidays.Contains(date);
    }

    /// <summary>Является ли дата сокращённым рабочим днём.</summary>
    public static bool IsShortenedDay(DateOnly date) => ShortenedDays.Contains(date);

    /// <summary>Конец рабочего дня для указанной даты.</summary>
    public static TimeSpan GetWorkEnd(DateOnly date)
        => IsShortenedDay(date) ? ShortenedEnd : NormalEnd;

    /// <summary>
    /// Последний допустимый слот записи — за 30 минут до конца рабочего дня.
    /// </summary>
    public static TimeSpan GetLastSlot(DateOnly date)
        => GetWorkEnd(date) - new TimeSpan(0, 30, 0);

    /// <summary>
    /// Возвращает список временных слотов (каждые 30 минут) для указанной даты
    /// с учётом рабочего времени, обеда и ограничения «до конца -30 мин».
    /// Для нерабочих дней возвращает пустой список.
    /// </summary>
    public static List<TimeSpan> GetSlots(DateOnly date)
    {
        if (IsHoliday(date)) return [];

        var slots    = new List<TimeSpan>();
        var lastSlot = GetLastSlot(date);
        var current  = WorkStart;
        var step     = new TimeSpan(0, 30, 0);

        while (current <= lastSlot)
        {
            // Пропускаем обеденный перерыв (12:00–12:30 и 12:30–13:00)
            if (current >= LunchStart && current < LunchEnd)
            {
                current += step;
                continue;
            }
            slots.Add(current);
            current += step;
        }

        return slots;
    }

    /// <summary>Информация о рабочем дне для API-ответа.</summary>
    public static CalendarDayInfo GetDayInfo(DateOnly date) => new()
    {
        IsHoliday     = IsHoliday(date),
        IsShortened   = IsShortenedDay(date),
        WorkStart     = WorkStart.ToString(@"hh\:mm"),
        WorkEnd       = IsHoliday(date) ? null : GetWorkEnd(date).ToString(@"hh\:mm"),
        LastSlot      = IsHoliday(date) ? null : GetLastSlot(date).ToString(@"hh\:mm"),
        LunchStart    = LunchStart.ToString(@"hh\:mm"),
        LunchEnd      = LunchEnd.ToString(@"hh\:mm"),
        DayOfWeek     = date.DayOfWeek.ToString()
    };
}

public class CalendarDayInfo
{
    public bool    IsHoliday   { get; set; }
    public bool    IsShortened { get; set; }
    public string  WorkStart   { get; set; } = string.Empty;
    public string? WorkEnd     { get; set; }
    public string? LastSlot    { get; set; }
    public string  LunchStart  { get; set; } = string.Empty;
    public string  LunchEnd    { get; set; } = string.Empty;
    public string  DayOfWeek   { get; set; } = string.Empty;
}
