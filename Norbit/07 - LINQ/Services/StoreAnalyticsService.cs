using StoreAnalytics.Models;

namespace StoreAnalytics.Services;

/// <summary>
/// Сервис для формирования аналитики интернет-магазина.
/// </summary>
public static class StoreAnalyticsService
{
    #region Public Methods

    /// <summary>
    /// Строит итоговый отчет по продажам и остаткам.
    /// </summary>
    public static StoreAnalyticsReport BuildReport(
        IEnumerable<Category> categories,
        IEnumerable<Supplier> suppliers,
        IEnumerable<Product> products,
        IEnumerable<Order> orders,
        decimal? minPrice,
        decimal? maxPrice,
        int? categoryId,
        string? searchText,
        int pageNumber,
        int pageSize)
    {
        #region Validation

        if (categories == null) throw new ArgumentNullException(nameof(categories));
        if (suppliers == null) throw new ArgumentNullException(nameof(suppliers));
        if (products == null) throw new ArgumentNullException(nameof(products));
        if (orders == null) throw new ArgumentNullException(nameof(orders));
        if (pageNumber < 1) throw new ArgumentOutOfRangeException(nameof(pageNumber));
        if (pageSize < 1) throw new ArgumentOutOfRangeException(nameof(pageSize));
        if (minPrice > maxPrice) throw new ArgumentException("minPrice не может быть больше maxPrice");

        var productsList = products.ToList();
        var ordersList = orders.ToList();

        if (productsList.Any(p => p.Price < 0 || p.StockQuantity < 0))
            throw new ArgumentException("Товары содержат отрицательную цену или остаток!");
            
        if (ordersList.SelectMany(o => o.Items).Any(i => i.Quantity <= 0 || i.UnitPrice < 0))
            throw new ArgumentException("Строки заказов содержат некорректные данные!");

        #endregion

        #region Catalog Formation

        var filteredProducts = from p in productsList
                               where p.IsActive
                               where !minPrice.HasValue || p.Price >= minPrice.Value
                               where !maxPrice.HasValue || p.Price <= maxPrice.Value
                               where !categoryId.HasValue || p.CategoryId == categoryId.Value
                               where string.IsNullOrWhiteSpace(searchText) || p.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
                               where p.StockQuantity > 0
                               select p;

        var catalogQuery = from p in filteredProducts
                           join c in categories on p.CategoryId equals c.Id into cGroup
                           from c in cGroup.DefaultIfEmpty()
                           join s in suppliers on p.SupplierId equals s.Id into sGroup
                           from s in sGroup.DefaultIfEmpty()
                           select new ProductCatalogItem(
                               p.Id,
                               p.Name,
                               c?.Name ?? "Неизвестная категория",
                               s?.Name ?? "Не указан",
                               p.Price,
                               decimal.Round(p.Price * 1.2m, 2, MidpointRounding.AwayFromZero),
                               p.StockQuantity == 0 
                                   ? "Нет в наличии" 
                                   : (p.StockQuantity <= 5 ? "Мало осталось" : "В наличии"),
                               p.IsActive
                           );

        // OrderBy обязателен перед Skip/Take для детерминированной пагинации.
        // ThenBy(Id) гарантирует стабильность при совпадении цен и имен.
        var catalogPage = catalogQuery
            .OrderBy(item => item.Price)
            .ThenBy(item => item.Name)
            .ThenBy(item => item.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        #endregion

        #region Category Report

        var categoryReportQuery = from c in categories
                                  join p in productsList on c.Id equals p.CategoryId into pGroup
                                  from p in pGroup.DefaultIfEmpty()
                                  group p by c.Name into g
                                  select new CategoryStockReport(
                                      g.Key,
                                      g.Count(p => p != null),
                                      g.Count(p => p != null && p.IsActive),
                                      g.Count(p => p != null && p.StockQuantity > 0),
                                      g.Sum(p => p?.StockQuantity ?? 0),
                                      g.Sum(p => (p?.Price ?? 0) * (p?.StockQuantity ?? 0)),
                                      g.Select(p => (decimal?)p?.Price).Average(),
                                      g.Select(p => (decimal?)p?.Price).Min(),
                                      g.Select(p => (decimal?)p?.Price).Max()
                                  );

        var categoryReports = categoryReportQuery.OrderBy(r => r.CategoryName).ToList();

        #endregion

        #region Sales Report

        // SelectMany используется для "разворачивания" коллекции Items в плоский список.
        // Обычный Join (внутреннее соединение) отбрасывает товары, которых нет в заказах.
        var salesQuery = ordersList
            .SelectMany(
                order => order.Items,
                (order, item) => new
                {
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    item.Quantity,
                    item.UnitPrice,
                    LineTotal = item.Quantity * item.UnitPrice
                })
            .Join(productsList,
                sale => sale.ProductId,
                product => product.Id,
                (sale, product) => new { sale, product })
            .GroupBy(x => new { x.product.Id, x.product.Name })
            .Select(g => new ProductSalesReport(
                g.Key.Id,
                g.Key.Name,
                g.Sum(x => x.sale.Quantity),
                // Distinct() необходим, так как один товар может быть в нескольких строках одного заказа
                g.Select(x => x.sale.OrderId).Distinct().Count(),
                g.Sum(x => x.sale.LineTotal)
            ))
            .OrderByDescending(r => r.Revenue)
            .ThenByDescending(r => r.TotalQuantity)
            .ThenBy(r => r.ProductName)
            .ThenBy(r => r.ProductId)
            .Take(5)
            .ToList();

        #endregion

        #region General Metrics & Demonstrations

        var totalProducts = productsList.Count;
        var activeProducts = productsList.Count(p => p.IsActive);
        var outOfStockProducts = productsList.Count(p => p.StockQuantity == 0);
        var totalStockValue = productsList.Sum(p => p.Price * p.StockQuantity);
        
        var avgActivePrice = productsList.Any(p => p.IsActive)
            ? productsList.Where(p => p.IsActive).Average(p => p.Price)
            : (decimal?)null;

        // Демонстрация методов
        var hasOutOfStock = productsList.Any(p => p.StockQuantity == 0); // True
        var allPricesNonNegative = productsList.All(p => p.Price >= 0); // True
        var expensiveProduct = productsList.FirstOrDefault(p => p.Price > 100_000m); 
        var singleCategory = categories.Single(c => c.Id == 4);

        #endregion

        return new StoreAnalyticsReport(
            totalProducts,
            activeProducts,
            outOfStockProducts,
            totalStockValue,
            avgActivePrice,
            catalogPage,
            categoryReports,
            salesQuery
        );
    }

    /// <summary>
    /// Выводит группировку товаров по категории и ценовому диапазону.
    /// </summary>
    public static void PrintCompositeGrouping(IEnumerable<Product> products)
    {
        var grouped = products
            .GroupBy(p => new
            {
                CategoryId = p.CategoryId,
                PriceRange = decimal.Floor(p.Price / 500m) * 500m
            })
            .OrderBy(g => g.Key.CategoryId)
            .ThenBy(g => g.Key.PriceRange);

        Console.WriteLine("\n*** Группировка по категории и ценовому диапазону (шаг 500) ***");
        foreach (var group in grouped)
        {
            Console.WriteLine($"Категория: {group.Key.CategoryId}, диапазон: {group.Key.PriceRange} - {group.Key.PriceRange + 499} (Товаров: {group.Count()})");
        }
    }

    #endregion
}