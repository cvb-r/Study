using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeTracker.API.Data;
using TimeTracker.API.Models;

namespace TimeTracker.API.Controllers;

/// <summary>Учет проектов компании (CRUD).</summary>
[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    /// <summary>Контекст базы данных.</summary>
    private readonly AppDbContext _context;

    /// <summary>Создает контроллер с контекстом базы данных.</summary>
    public ProjectsController(AppDbContext context) => _context = context;

    #region Чтение (GET)

    /// <summary>Получить список всех проектов.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Project>>> GetProjects() =>
        await _context.Projects.AsNoTracking().OrderBy(p => p.Name).ToListAsync();

    /// <summary>Получить проект по идентификатору.</summary>
    /// <param name="id">Идентификатор проекта.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<Project>> GetProject(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        return project == null
            ? NotFound()
            : project;
    }

    #endregion

    #region Создание и изменение (POST, PUT, DELETE)

    /// <summary>Добавить проект (название и код обязательны).</summary>
    /// <param name="project">Данные нового проекта.</param>
    [HttpPost]
    public async Task<ActionResult<Project>> CreateProject(Project project)
    {
        _context.Projects.Add(project);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, project);
    }

    /// <summary>Изменить проект.</summary>
    /// <param name="id">Идентификатор проекта.</param>
    /// <param name="project">Новые данные проекта.</param>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProject(int id, Project project)
    {
        if (id != project.Id)
        {
            return BadRequest(new { message = "Идентификатор в адресе не совпадает с идентификатором проекта." });
        }

        var existing = await _context.Projects.FindAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        existing.Name = project.Name;
        existing.Code = project.Code;
        existing.IsActive = project.IsActive;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Удалить проект. Вместе с проектом удаляются его задачи и их проводки.</summary>
    /// <param name="id">Идентификатор проекта.</param>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProject(int id)
    {
        var project = await _context.Projects.FindAsync(id);
        if (project == null)
        {
            return NotFound();
        }

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    #endregion
}
