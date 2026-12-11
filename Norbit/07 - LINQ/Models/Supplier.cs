namespace StoreAnalytics.Models;

/// <summary>
/// Модель поставщика.
/// </summary>
public sealed record Supplier(
    int Id,
    string Name,
    decimal Rating);