# Работа с базой данных из кода (ADO.NET и Entity Framework Core)

Консольная утилита, реализующая CRUD-запросы к базе данных SQL Server двумя разными способами.

## Описание
Проект демонстрирует два подхода к работе с БД:
1. **ADO.NET (`AdoNetRepository.cs`):** работа через "сырые" SQL-запросы с использованием `SqlConnection`, `SqlCommand` и `SqlDataReader`.
2. **Entity Framework Core (`EfCoreRepository.cs`):** работа через ORM, с использованием `DbContext` и LINQ-запросов.

Строка подключения к базе данных вынесена в файл конфигурации `appsettings.json` и считывается с помощью `Microsoft.Extensions.Configuration`.

## Технологии
* C# (.NET)
* ADO.NET
* Entity Framework Core
* SQL Server
* JSON Configuration
