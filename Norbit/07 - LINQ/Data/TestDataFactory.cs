using StoreAnalytics.Models;

namespace StoreAnalytics.Data;

/// <summary>
/// Фабрика для генерации тестовых данных.
/// </summary>
public static class TestDataFactory
{
    #region Data Generation

    public static (List<Category>, List<Supplier>, List<Product>, List<Order>) CreateTestData()
    {
        var categories = new List<Category>
        {
            new(1, "Электроника"),
            new(2, "Книги"),
            new(3, "Одежда"),
            new(4, "Пустая категория")
        };

        var suppliers = new List<Supplier>
        {
            new(1, "ООО ТехноСити", 4.5m),
            new(2, "ИП Иванов", 3.8m),
            new(3, "КнигоМир", 4.9m),
            new(4, "Стиль", 4.1m),
            new(5, "Поставщик без товаров", 5.0m)
        };

        var dt = new DateTime(2026, 1, 15);

        var products = new List<Product>
        {
            new(1, "Смартфон", 1, 1, 50000m, 10, true, dt),
            new(2, "Ноутбук", 1, 1, 80000m, 5, true, dt),
            new(3, "Планшет", 1, null, 30000m, 0, true, dt),
            new(4, "Книга C#", 2, 3, 1500m, 20, true, dt),
            new(5, "Книга LINQ", 2, 3, 1500m, 15, true, dt),
            new(6, "Футболка", 3, 4, 1000m, 3, true, dt),
            new(7, "Джинсы", 3, 4, 3000m, 2, false, dt),
            new(8, "Мышь", 1, 1, 2000m, 50, true, dt),
            new(9, "Клавиатура", 1, 1, 4000m, 30, true, dt),
            new(10, "Монитор", 1, 2, 25000m, 10, true, dt),
            new(11, "Товар 11", 1, 1, 100m, 1, true, dt),
            new(12, "Товар 12", 2, 3, 200m, 1, true, dt),
            new(13, "Товар 13", 2, 3, 300m, 1, true, dt),
            new(14, "Товар 14", 3, 4, 400m, 1, true, dt),
            new(15, "Товар 15", 3, 4, 500m, 1, true, dt),
            new(16, "Товар 16", 1, 1, 600m, 1, true, dt),
            new(17, "Товар 17", 1, 1, 700m, 1, true, dt),
            new(18, "Товар 18", 1, 1, 800m, 1, true, dt),
            new(19, "Товар 19", 1, 1, 900m, 1, true, dt),
            new(20, "Товар никогда не купленный", 1, 1, 120000m, 5, true, dt)
        };

        var orders = new List<Order>
        {
            new(1, 101, dt.AddDays(1), new List<OrderItem> { new(1, 1, 50000m), new(8, 2, 2000m) }),
            new(2, 102, dt.AddDays(2), new List<OrderItem> { new(1, 1, 50000m), new(4, 1, 1500m) }),
            new(3, 103, dt.AddDays(3), new List<OrderItem> { new(2, 1, 80000m), new(5, 2, 1500m), new(9, 1, 4000m) }),
            new(4, 104, dt.AddDays(4), new List<OrderItem> { new(6, 3, 1000m), new(10, 1, 25000m) }),
            new(5, 101, dt.AddDays(5), new List<OrderItem> { new(9, 1, 4000m), new(10, 1, 25000m), new(1, 2, 50000m) }),
            new(6, 105, dt.AddDays(6), new List<OrderItem> { new(4, 2, 1500m), new(5, 1, 1500m) }),
            new(7, 106, dt.AddDays(7), new List<OrderItem> { new(11, 1, 100m), new(12, 1, 200m), new(13, 1, 300m) }),
            new(8, 107, dt.AddDays(8), new List<OrderItem> { new(13, 1, 300m), new(14, 1, 400m), new(15, 1, 500m), new(16, 1, 600m) })
        };

        return (categories, suppliers, products, orders);
    }

    #endregion
}