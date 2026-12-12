using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeTracker.API.Data;
using TimeTracker.API.Models;

namespace TimeTracker.API.Controllers;

/// <summary>
/// Учет проводок (факт списания рабочего времени).
/// Бизнес-правила: часы - положительное число не больше 24; суммарно за один день - не больше 24 часов;
/// при заведении проводки нельзя выбрать неактивную задачу; если задача стала неактивной после
/// заведения проводки, поле «Задача» у такой проводки изменять запрещено.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TimeEntriesController : ControllerBase
{
    #region Константы бизнес-правил

    /// <summary>Максимальная сумма часов за один день.</summary>
    public const double DailyLimitHours = 24.0;

    /// <summary>Норма рабочего дня для «стикера».</summary>
    public const double DailyNormHours = 8.0;

    #endregion

    /// <summary>Контекст базы данных.</summary>
    private readonly AppDbContext _context;

    /// <summary>Создает контроллер с контекстом базы данных.</summary>
    public TimeEntriesController(AppDbContext context) => _context = context;

    #region Чтение и сводки (GET)

    /// <summary>
    /// Получить список проводок.
    /// Без параметров - за все время; date=ГГГГ-ММ-ДД - за конкретный день (выбор из календаря);
    /// month=ГГГГ-ММ - за месяц.
    /// </summary>
    /// <param name="date">Фильтр по дню (формат ГГГГ-ММ-ДД).</param>
    /// <param name="month">Фильтр по месяцу (формат ГГГГ-ММ).</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TimeEntry>>> GetEntries(
        [FromQuery] DateOnly? date,
        [FromQuery] string? month)
    {
        var query = _context.TimeEntries
            .AsNoTracking()
            .Include(e => e.Task)
            .ThenInclude(t => t!.Project)
            .AsQueryable();

        if (date.HasValue)
        {
            query = query.Where(e => e.Date == date.Value);
        }

        if (!string.IsNullOrWhiteSpace(month))
        {
            if (!DateOnly.TryParseExact(month, "yyyy-MM", out var monthStart))
            {
                return BadRequest(new { message = "Месяц указывается в формате ГГГГ-ММ, например 2026-12." });
            }

            var monthEnd = monthStart.AddMonths(1).AddDays(-1);
            query = query.Where(e => e.Date >= monthStart && e.Date <= monthEnd);
        }

        return await query
            .OrderByDescending(e => e.Date)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    /// <summary>Получить проводку по идентификатору.</summary>
    /// <param name="id">Идентификатор проводки.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<TimeEntry>> GetEntry(int id)
    {
        var entry = await _context.TimeEntries
            .Include(e => e.Task)
            .ThenInclude(t => t!.Project)
            .FirstOrDefaultAsync(e => e.Id == id);
        return entry == null
            ? NotFound()
            : entry;
    }

    /// <summary>
    /// Сводка по выбранному дню - данные для «стикера»:
    /// меньше 8 часов - under (желтый), ровно 8 - ok (зеленый), больше 8 - over (красный).
    /// </summary>
    /// <param name="date">Дата сводки (формат ГГГГ-ММ-ДД).</param>
    [HttpGet("summary")]
    public async Task<ActionResult<object>> GetDaySummary([FromQuery] DateOnly date)
    {
        var total = await _context.TimeEntries
            .Where(e => e.Date == date)
            .SumAsync(e => (double?)e.Hours) ?? 0.0;

        var status = total < DailyNormHours
            ? "under"
            : (total == DailyNormHours
                ? "ok"
                : "over");
        var statusText = status == "under"
            ? $"Недостаточно: {total} ч из 8"
            : status == "ok"
                ? "Достаточно: 8 ч"
                : $"Избыточно: {total} ч";

        return Ok(new { date, totalHours = total, status, statusText });
    }

    /// <summary>Визуализация: сумма часов и цвет стикера по каждому дню месяца.</summary>
    /// <param name="year">Год (например 2026).</param>
    /// <param name="month">Месяц 1-12.</param>
    [HttpGet("stats")]
    public async Task<ActionResult<IEnumerable<object>>> GetMonthlyStats([FromQuery] int year, [FromQuery] int month)
    {
        var stats = await _context.TimeEntries
            .Where(e => e.Date.Year == year && e.Date.Month == month)
            .GroupBy(e => e.Date)
            .Select(g => new
            {
                Date = g.Key,
                TotalHours = g.Sum(e => e.Hours),
                // Логика стикеров: меньше нормы - желтый, ровно норма - зеленый, больше - красный
                ColorStatus = g.Sum(e => e.Hours) < DailyNormHours
                    ? "Yellow"
                    : (g.Sum(e => e.Hours) == DailyNormHours
                        ? "Green"
                        : "Red")
            })
            .OrderBy(x => x.Date)
            .ToListAsync();

        return Ok(stats);
    }

    #endregion

    #region Заведение и изменение проводок (POST, PUT)

    /// <summary>Завести проводку (списать время на задачу).</summary>
    /// <param name="entry">Дата, часы (0-24), описание и задача.</param>
    [HttpPost]
    public async Task<ActionResult<TimeEntry>> CreateEntry(TimeEntry entry)
    {
        // 1. Часы: положительное число, не больше 24
        if (entry.Hours <= 0 || entry.Hours > DailyLimitHours)
        {
            return BadRequest(new { message = "Количество часов должно быть положительным числом не больше 24." });
        }

        // 2. Задача должна существовать и быть активной
        var task = await _context.Tasks.FindAsync(entry.TaskId);
        if (task == null || !task.IsActive)
        {
            return BadRequest(new { message = "Нельзя выбрать неактивную задачу." });
        }

        // 3. Суммарно за один день - не больше 24 часов
        var existingHours = await _context.TimeEntries
            .Where(e => e.Date == entry.Date)
            .SumAsync(e => (double?)e.Hours) ?? 0.0;

        if (existingHours + entry.Hours > DailyLimitHours)
        {
            return BadRequest(new
            {
                message = $"Суммарное количество часов за день не может превышать 24. В этот день уже внесено {existingHours} ч."
            });
        }

        _context.TimeEntries.Add(entry);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetEntry), new { id = entry.Id }, entry);
    }

    /// <summary>Редактировать проводку.</summary>
    /// <param name="id">Идентификатор проводки.</param>
    /// <param name="entry">Новые значения полей.</param>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateEntry(int id, TimeEntry entry)
    {
        if (id != entry.Id)
        {
            return BadRequest(new { message = "Идентификатор в адресе не совпадает с идентификатором проводки." });
        }

        var existing = await _context.TimeEntries.Include(e => e.Task).FirstOrDefaultAsync(e => e.Id == id);
        if (existing == null)
        {
            return NotFound();
        }

        // 1. Часы: положительное число, не больше 24
        if (entry.Hours <= 0 || entry.Hours > DailyLimitHours)
        {
            return BadRequest(new { message = "Количество часов должно быть положительным числом не больше 24." });
        }

        // 2. Если задача проводки стала неактивной, поле «Задача» изменять запрещено
        bool taskChanged = existing.TaskId != entry.TaskId;
        if (existing.Task != null && !existing.Task.IsActive && taskChanged)
        {
            return BadRequest(new { message = "Задача неактивна - поле «Задача» нельзя изменять." });
        }

        // 3. Новая задача (при смене) должна существовать и быть активной
        if (taskChanged)
        {
            var newTask = await _context.Tasks.FindAsync(entry.TaskId);
            if (newTask == null || !newTask.IsActive)
            {
                return BadRequest(new { message = "Нельзя выбрать неактивную задачу." });
            }
        }

        // 4. Сумма за день без учета самой проводки + новые часы - не больше 24
        var otherHours = await _context.TimeEntries
            .Where(e => e.Date == entry.Date && e.Id != id)
            .SumAsync(e => (double?)e.Hours) ?? 0.0;

        if (otherHours + entry.Hours > DailyLimitHours)
        {
            return BadRequest(new
            {
                message = $"Суммарное количество часов за день не может превышать 24. Без этой проводки в этот день уже внесено {otherHours} ч."
            });
        }

        existing.Date = entry.Date;
        existing.Hours = entry.Hours;
        existing.Description = entry.Description;
        existing.TaskId = entry.TaskId;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    #endregion

    #region Удаление (DELETE)

    /// <summary>Удалить проводку.</summary>
    /// <param name="id">Идентификатор проводки.</param>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteEntry(int id)
    {
        var entry = await _context.TimeEntries.FindAsync(id);
        if (entry == null)
        {
            return NotFound();
        }

        _context.TimeEntries.Remove(entry);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    #endregion
}
