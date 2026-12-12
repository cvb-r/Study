using System.ComponentModel.DataAnnotations;

namespace TimeTracker.API.Models;

/// <summary>Проводка - факт списания рабочего времени на задачу.</summary>
public class TimeEntry
{
    #region Свойства (колонки таблицы)

    /// <summary>Идентификатор.</summary>
    public int Id { get; set; }

    /// <summary>Дата проводки (дата без учета времени).</summary>
    public DateOnly Date { get; set; }

    /// <summary>Количество часов (положительное число, не более 24).</summary>
    [Range(0.01, 24, ErrorMessage = "Количество часов должно быть положительным числом не больше 24.")]
    public double Hours { get; set; }

    /// <summary>Описание (текстовое однострочное поле).</summary>
    [StringLength(500, ErrorMessage = "Описание не должно превышать 500 символов.")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Ссылка на задачу, на которую списано время.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Укажите задачу.")]
    public int TaskId { get; set; }

    /// <summary>Задача проводки.</summary>
    public ProjectTask? Task { get; set; }

    #endregion
}
