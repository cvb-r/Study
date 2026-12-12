using System.ComponentModel.DataAnnotations;

namespace TimeTracker.API.Models;

/// <summary>Проект компании - на него заводятся задачи и списывается рабочее время.</summary>
public class Project
{
    #region Свойства (колонки таблицы)

    /// <summary>Идентификатор.</summary>
    public int Id { get; set; }

    /// <summary>Название проекта (обязательно, до 200 символов).</summary>
    [Required(ErrorMessage = "Название проекта обязательно.")]
    [StringLength(200, ErrorMessage = "Название проекта не должно превышать 200 символов.")]
    public string Name { get; set; } = string.Empty;

    /// <summary>Краткий код проекта (обязателен, до 50 символов), например WEB-SITE.</summary>
    [Required(ErrorMessage = "Код проекта обязателен.")]
    [StringLength(50, ErrorMessage = "Код проекта не должен превышать 50 символов.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Признак активности проекта.</summary>
    public bool IsActive { get; set; }

    #endregion
}
