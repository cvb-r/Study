namespace StoreAnalytics.Models;

/// <summary>
/// Модель категории товаров.
/// </summary>
public sealed record Category(
    int Id,
    string Name);