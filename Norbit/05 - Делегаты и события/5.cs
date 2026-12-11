using System;
using System.Collections.Generic;
using System.Linq;

#region Models & Delegates

public sealed class OrderItem
{
    public OrderItem(string name, decimal price, int quantity)
    {
        Name = name;
        Price = price;
        Quantity = quantity;
    }

    public string Name { get; }
    public decimal Price { get; }
    public int Quantity { get; }
}

public sealed class OrderProcessedEventArgs : EventArgs
{
    public OrderProcessedEventArgs(
        int orderId,
        decimal total,
        int processedItemsCount,
        DateTimeOffset processedAt)
    {
        OrderId = orderId;
        Total = total;
        ProcessedItemsCount = processedItemsCount;
        ProcessedAt = processedAt;   
    }

    public int OrderId { get; }
    public decimal Total { get; }
    public int ProcessedItemsCount { get; }
    public DateTimeOffset ProcessedAt { get; }
}

public delegate decimal ItemTotalCalculator(
    OrderItem item,
    decimal transformedUnitPrice);

#endregion

#region OrderProcessor Class

public sealed class OrderProcessor
{
    #region Events

    public event EventHandler<OrderProcessedEventArgs>? OrderProcessed;

    #endregion

    #region Methods

    /// <summary>
    /// Обрабатывает заказ, применяя фильтрацию, трансформацию цен и расчет итогов.
    /// </summary>
    public decimal Process(
        int orderId,
        IEnumerable<OrderItem> items,
        Predicate<OrderItem> shouldProcess,
        Func<decimal, decimal> transformPrice,
        ItemTotalCalculator calculateItemTotal,
        Action<string>? log = null)
    {
        if (items == null) throw new ArgumentNullException(nameof(items));
        if (shouldProcess == null) throw new ArgumentNullException(nameof(shouldProcess));
        if (transformPrice == null) throw new ArgumentNullException(nameof(transformPrice));
        if (calculateItemTotal == null) throw new ArgumentNullException(nameof(calculateItemTotal));
        if (orderId <= 0) throw new ArgumentException("ID заказа должен быть положительным!", nameof(orderId));

        log?.Invoke($"[Начало] Обработка заказа #{orderId}");
        decimal total = 0;
        var processedCount = 0;
        
        foreach (var item in items)
        {
            if (item.Price < 0) throw new ArgumentException($"Цена товара '{item.Name}' не может быть отрицательной!");
            if (item.Quantity <= 0) throw new ArgumentException($"Кол-во товара '{item.Name}' должно быть положительным!");
            
            if (!shouldProcess(item))
            {
                log?.Invoke($"[Пропуск] Товар '{item.Name}' исключен из расчёта.");
                continue;
            }

            var transformedPrice = transformPrice(item.Price);
            log?.Invoke($"[Трансформация] Цена товара: '{item.Name}': {item.Price} -> {transformedPrice}");

            var itemTotal = calculateItemTotal(item, transformedPrice);
            log?.Invoke($"[Расчёт] Стоимость позиции '{item.Name}': {itemTotal}");
            
            total += itemTotal;
            processedCount++;
        }

        log?.Invoke($"[Завершение] Заказ #{orderId} обработан. Итого: {total}. Позиций: {processedCount}");

        var eventArgs = new OrderProcessedEventArgs(orderId, total, processedCount, DateTimeOffset.Now);
        OnOrderProcessed(eventArgs);
        
        return total;
    }

    /// <summary>
    /// Безопасный вызов события с обработкой исключений каждого подписчика.
    /// </summary>
    private void OnOrderProcessed(OrderProcessedEventArgs e)
    {
        var handlers = OrderProcessed;
        if (handlers == null) return;
        
        foreach (EventHandler<OrderProcessedEventArgs> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, e);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Ошибка подписчика] {ex.Message}");
            }
        }
    }

    #endregion
}

#endregion

#region Program Class

public class Program
{
    public static void Main()
    {
        var processor = new OrderProcessor();
        
        processor.OrderProcessed += (sender, e) =>
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[Подписчик 1] Заказ {e.OrderId} успешно обработан. Сумма: {e.Total:C}");
            Console.ResetColor();
        };

        processor.OrderProcessed += (sender, e) =>
        {
            throw new Exception("Искусственная ошибка во втором подписчике!");
        };

        processor.OrderProcessed += (sender, e) =>
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"[Подписчик 3] Получено уведомление. Время: {e.ProcessedAt:HH:mm:ss}");
            Console.ResetColor();
        };

        var items = new List<OrderItem>
        {
            new("Ноутбук", 1000m, 1),
            new("Мышь", 50m, 2),
            new("Коврик", 20m, 1),
            new("Бракованный товар", -10m, 1)
        };

        var minPrice = 30m;
        Predicate<OrderItem> filter = item => item.Price >= minPrice;
        Func<decimal, decimal> applyDiscount = static price => price * 0.9m;
        ItemTotalCalculator calcTotal = (item, price) => price * item.Quantity;
        Action<string> logger = message => Console.WriteLine(message);

        try
        {
            Console.WriteLine("### Старт обработки ###");
            var validItems = items.Where(i => i.Price >= 0).ToList();
            var total = processor.Process(
                orderId: 101,
                items: validItems,
                shouldProcess: filter,
                transformPrice: applyDiscount,
                calculateItemTotal: calcTotal,
                log: logger
            );

            Console.WriteLine($"\nИтоговая стоимость заказа: {total}");
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n[ОШИБКА] {ex.Message}");
            Console.ResetColor();
        }
    }
}

#endregion