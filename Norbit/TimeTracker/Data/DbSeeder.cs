using TimeTracker.API.Models;

namespace TimeTracker.API.Data;

/// <summary>
/// Наполнение базы демонстрационными данными при первом запуске,
/// чтобы сразу можно было делать скриншоты и пробовать интерфейс.
/// Даты проводок считаются от текущего дня: сегодня внесено ровно 8 ч (зеленый стикер),
/// вчера 7.5 ч (желтый), три дня назад 9 ч (красный).
/// </summary>
public static class DbSeeder
{
    #region Демо-данные: проекты, задачи, проводки

    /// <summary>Наполняет базу демонстрационными данными, если она еще пуста.</summary>
    public static void Seed(AppDbContext db)
    {
        if (db.Projects.Any())
        {
            return;
        }

        var site = new Project { Name = "Редизайн корпоративного сайта", Code = "WEB-SITE", IsActive = true };
        var mobile = new Project { Name = "Мобильное приложение", Code = "MOB-APP", IsActive = true };
        var portal = new Project { Name = "Внутренний портал", Code = "INTRANET", IsActive = false };

        var layout = new ProjectTask { Name = "Верстка главной страницы", Project = site, IsActive = true };
        var api = new ProjectTask { Name = "Разработка REST API", Project = mobile, IsActive = true };
        var profile = new ProjectTask { Name = "Экран профиля пользователя", Project = mobile, IsActive = true };
        var archived = new ProjectTask { Name = "Настройка серверов (закрыта)", Project = portal, IsActive = false };

        var today = DateOnly.FromDateTime(DateTime.Today);

        db.Projects.AddRange(site, mobile, portal);
        db.Tasks.AddRange(layout, api, profile, archived);
        db.TimeEntries.AddRange(
            new TimeEntry { Date = today, Hours = 3, Description = "Разработка макета главной", Task = layout },
            new TimeEntry { Date = today, Hours = 5, Description = "Написание контроллеров API", Task = api },
            new TimeEntry { Date = today.AddDays(-1), Hours = 7.5, Description = "Правки верстки по замечаниям", Task = layout },
            new TimeEntry { Date = today.AddDays(-3), Hours = 9, Description = "Отладка экрана профиля", Task = profile });

        db.SaveChanges();
    }

    #endregion
}
