namespace StoreAnalytics.Models;

/// <summary>
/// Модель позиции в заказе.
/// </summary>
public sealed record OrderItem(
    int ProductId,
    int Quantity,
    decimal UnitPrice);

/// <summary>
/// Модель заказа.
/// </summary>
public sealed record Order(
    int Id,
    int CustomerId,
    DateTime CreatedAt,
    IReadOnlyList<OrderItem> Items);