using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TimeTracker.API.Data;

var builder = WebApplication.CreateBuilder(args);

#region Настройка сервисов: база данных, контроллеры, Swagger, CORS

// Entity Framework Core + SQLite.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=timetracker.db"));

builder.Services.AddControllers()
    // Навигационные свойства (Task -> Project -> Tasks) не зацикливаются при сериализации в JSON.
    .AddJsonOptions(o => o.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles);

builder.Services.AddEndpointsApiExplorer();

// Swagger: автодокументация строится из XML-комментариев /// <summary> контроллеров и моделей.
builder.Services.AddSwaggerGen(options =>
{
    // Название API в шапке Swagger-страницы (по умолчанию берётся имя сборки - файл .csproj).
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "TimeTracker API", Version = "v1" });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// CORS: разрешаем запросы от любого источника, чтобы Vue-интерфейс работал без настроек.
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
    });
});

#endregion

var app = builder.Build();

#region Конвейер обработки запросов: Swagger, CORS, маршруты контроллеров

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.MapControllers();

#endregion

#region Инициализация базы данных: создание и демо-данные при первом запуске

// Автоматическое создание БД при старте и наполнение демонстрационными данными.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    DbSeeder.Seed(db);
}

#endregion

app.Run();
