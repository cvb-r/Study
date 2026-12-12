using System.ComponentModel.DataAnnotations;

namespace TimeTracker.API.Models;

/// <summary>Задача внутри проекта - на неё заводятся проводки (списание времени).</summary>
public class ProjectTask
{
    #region Свойства (колонки таблицы)

    /// <summary>Идентификатор.</summary>
    public int Id { get; set; }

    /// <summary>Название задачи (обязательно, до 200 символов).</summary>
    [Required(ErrorMessage = "Название задачи обязательно.")]
    [StringLength(200, ErrorMessage = "Название задачи не должно превышать 200 символов.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Идентификатор проекта, к которому относится задача.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Укажите проект.")]
    public int ProjectId { get; set; }

    /// <summary>Проект, к которому относится задача.</summary>
    public Project? Project { get; set; }

    /// <summary>Признак активности задачи (по неактивной задаче нельзя завести проводку).</summary>
    public bool IsActive { get; set; }

    #endregion
}
