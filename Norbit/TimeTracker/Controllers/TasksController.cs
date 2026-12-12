using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeTracker.API.Data;
using TimeTracker.API.Models;

namespace TimeTracker.API.Controllers;

/// <summary>Учет задач (CRUD). Каждая задача относится ровно к одному проекту.</summary>
[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    /// <summary>Контекст базы данных.</summary>
    private readonly AppDbContext _context;

    /// <summary>Создает контроллер с контекстом базы данных.</summary>
    public TasksController(AppDbContext context) => _context = context;

    #region Чтение (GET)

    /// <summary>
    /// Получить список задач.
    /// onlyActive=true - только активные задачи (для выбора при заведении проводки);
    /// projectId - фильтр по проекту.
    /// </summary>
    /// <param name="onlyActive">Только активные задачи.</param>
    /// <param name="projectId">Идентификатор проекта для фильтра.</param>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProjectTask>>> GetTasks(
        [FromQuery] bool? onlyActive,
        [FromQuery] int? projectId)
    {
        var query = _context.Tasks.AsNoTracking().Include(t => t.Project).AsQueryable();

        if (onlyActive == true)
        {
            query = query.Where(t => t.IsActive);
        }

        if (projectId.HasValue)
        {
            query = query.Where(t => t.ProjectId == projectId.Value);
        }

        return await query.OrderBy(t => t.Name).ToListAsync();
    }

    /// <summary>Получить задачу по идентификатору.</summary>
    /// <param name="id">Идентификатор задачи.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectTask>> GetTask(int id)
    {
        var task = await _context.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == id);
        return task == null
            ? NotFound()
            : task;
    }

    #endregion

    #region Создание и изменение (POST, PUT, DELETE)

    /// <summary>Добавить задачу в проект.</summary>
    /// <param name="task">Данные новой задачи (проект должен существовать).</param>
    [HttpPost]
    public async Task<ActionResult<ProjectTask>> CreateTask(ProjectTask task)
    {
        var projectExists = await _context.Projects.AnyAsync(p => p.Id == task.ProjectId);
        if (!projectExists)
        {
            return BadRequest(new { message = "Проект не найден - укажите существующий проект." });
        }

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
    }

    /// <summary>Изменить задачу (название, проект, признак активности).</summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="task">Новые данные задачи.</param>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateTask(int id, ProjectTask task)
    {
        if (id != task.Id)
        {
            return BadRequest(new { message = "Идентификатор в адресе не совпадает с идентификатором задачи." });
        }

        var existing = await _context.Tasks.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        var projectExists = await _context.Projects.AnyAsync(p => p.Id == task.ProjectId);
        if (!projectExists)
        {
            return BadRequest(new { message = "Проект не найден - укажите существующий проект." });
        }

        existing.Name = task.Name;
        existing.ProjectId = task.ProjectId;
        existing.IsActive = task.IsActive;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удалить задачу. Вместе с задачей удаляются её проводки.</summary>
    /// <param name="id">Идентификатор задачи.</param>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteTask(int id)
    {
        var task = await _context.Tasks.FindAsync(id);
        if (task == null)
        {
            return NotFound();
        }

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    #endregion
}
