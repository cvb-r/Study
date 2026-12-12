using Microsoft.EntityFrameworkCore;
using TimeTracker.API.Models;

namespace TimeTracker.API.Data;

/// <summary>Контекст Entity Framework Core - хранение данных в SQLite (файл timetracker.db).</summary>
public class AppDbContext : DbContext
{
    /// <summary>Создает контекст с заданными параметрами подключения.</summary>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    #region Наборы данных (таблицы)

    /// <summary>Проекты компании.</summary>
    public DbSet<Project> Projects { get; set; }

    /// <summary>Задачи (каждая относится ровно к одному проекту).</summary>
    public DbSet<ProjectTask> Tasks { get; set; }

    /// <summary>Проводки - факты списания рабочего времени.</summary>
    public DbSet<TimeEntry> TimeEntries { get; set; }

    #endregion

    #region Настройка связей и каскадного удаления

    /// <summary>Задача относится к одному проекту, проводка - к одной задаче; удаление каскадное.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // При удалении проекта удаляются его задачи, при удалении задачи - её проводки.
        modelBuilder.Entity<ProjectTask>()
            .HasOne(t => t.Project)
            .WithMany()
            .HasForeignKey(t => t.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<TimeEntry>()
            .HasOne(e => e.Task)
            .WithMany()
            .HasForeignKey(e => e.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }

    #endregion
}
