using StoreAnalytics.Data;
using StoreAnalytics.Services;
using System;
using System.Linq;

namespace StoreAnalytics;

#region Program Class

public class Program
{
    public static void Main()
    {
        #region Setup

        var (categories, suppliers, products, orders) = TestDataFactory.CreateTestData();
        Console.WriteLine("*** Запуск аналитики ***\n");

        #endregion

        #region LINQ Demonstration

        // AsQueryable() создает обертку IQueryable<T>.
        var queryableProducts = products.AsQueryable();
        
        // AsEnumerable() возвращает IEnumerable<T>, отсекая возможности IQueryable.
        var enumerableProducts = queryableProducts.AsEnumerable();
        Console.WriteLine($"Демонстрация IEnumerable/IQueryable: {enumerableProducts.Count()} товаров в базе.\n");
        
        Console.WriteLine("*** Демонстрация отложенного выполнения ***");
        var deferredQuery = products.Where(p => p.Price > 0);
        
        products.Add(new StoreAnalytics.Models.Product(99, "Новый товар", 1, 1, 100m, 10, true, DateTime.Now));
        Console.WriteLine($"Кол-во товаров: {deferredQuery.Count()}");
        
        var materializedList = deferredQuery.ToList(); 
        products.Add(new StoreAnalytics.Models.Product(100, "Еще один товар", 1, 1, 200m, 10, true, DateTime.Now));
        
        Console.WriteLine($"Размер материализованного списка: {materializedList.Count}");
        Console.WriteLine($"Размер отложенного запроса: {deferredQuery.Count()}\n");

        #endregion

        #region Report Execution

        try
        {
            var report = StoreAnalyticsService.BuildReport(
                categories, suppliers, products, orders,
                minPrice: null, maxPrice: null, categoryId: null, searchText: null,
                pageNumber: 1, pageSize: 5);

            Console.WriteLine("*** Общие показатели ***");
            Console.WriteLine($"Всего товаров: {report.TotalProducts}");
            Console.WriteLine($"Активных: {report.ActiveProducts}");
            Console.WriteLine($"Нет в наличии: {report.OutOfStockProducts}");
            Console.WriteLine($"Стоимость запасов: {report.TotalStockValue:C}");
            Console.WriteLine($"Средняя цена активных: {report.AverageActiveProductPrice:C}\n");

            Console.WriteLine("*** Каталог #1 ***");
            foreach (var item in report.CatalogPage)
            {
                Console.WriteLine($"[{item.Id}] {item.Name} | Кат: {item.CategoryName} | Пост: {item.SupplierName} | Цена: {item.Price:C} | С НДС: {item.PriceWithTax:C} | {item.StockStatus}");
            }

            Console.WriteLine("\n*** Отчёт по категориям ***");
            foreach (var cat in report.Categories)
            {
                Console.WriteLine($"{cat.CategoryName}: Товаров={cat.ProductCount}, Активных={cat.ActiveProductCount}, На складе={cat.InStockProductCount}, Остаток={cat.TotalStockQuantity}, Стоимость={cat.TotalStockValue:C}, Ср.цена={cat.AveragePrice:C}, Мин={cat.MinPrice:C}, Макс={cat.MaxPrice:C}");
            }

            Console.WriteLine("\n*** Топ 5 продаж ***");
            foreach (var sale in report.TopSellingProducts)
            {
                Console.WriteLine($"{sale.ProductName}: Продано={sale.TotalQuantity} шт., Заказов={sale.OrdersCount}, Выручка={sale.Revenue:C}");
            }

            StoreAnalyticsService.PrintCompositeGrouping(products);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }

        #endregion
    }
}

#endregion