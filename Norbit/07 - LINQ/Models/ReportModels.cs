namespace StoreAnalytics.Models;

/// <summary>
/// DTO для вывода элемента каталога.
/// </summary>
public sealed record ProductCatalogItem(
    int Id,
    string Name,
    string CategoryName,
    string SupplierName,
    decimal Price,
    decimal PriceWithTax,
    string StockStatus,
    bool IsActive);

/// <summary>
/// Итоговый отчет аналитики магазина.
/// </summary>
public sealed record StoreAnalyticsReport(
    int TotalProducts,
    int ActiveProducts,
    int OutOfStockProducts,
    decimal TotalStockValue,
    decimal? AverageActiveProductPrice,
    IReadOnlyList<ProductCatalogItem> CatalogPage,
    IReadOnlyList<CategoryStockReport> Categories,
    IReadOnlyList<ProductSalesReport> TopSellingProducts);

/// <summary>
/// Отчет по остаткам на складе в разрезе категорий.
/// </summary>
public sealed record CategoryStockReport(
    string CategoryName,
    int ProductCount,
    int ActiveProductCount,
    int InStockProductCount,
    int TotalStockQuantity,
    decimal TotalStockValue,
    decimal? AveragePrice,
    decimal? MinPrice,
    decimal? MaxPrice);

/// <summary>
/// Отчет по продажам конкретного товара.
/// </summary>
public sealed record ProductSalesReport(
    int ProductId,
    string ProductName,
    int TotalQuantity,
    int OrdersCount,
    decimal Revenue);