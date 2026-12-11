using OrderProcessor;

Order[] orders =
[
    Order.Create("O001", "C001", [
        new OrderLine(new ProductId("P002"), 3),
        new OrderLine(new ProductId("P002"), 2),
        // new OrderLine(new ProductId("P001"), 4),
        // new OrderLine(new ProductId("P003"), 1),
        // new OrderLine(new ProductId("P002"), 2)
    ]),

    // Order.Create("O002", "C002", [new OrderLine(new ProductId("P001"), 4), new OrderLine(new ProductId("P002"), 4)]),
    // Order.Create("O003", "C002", [new OrderLine(new ProductId("P003"), 5)]),
    // Order.Create("O004", "C001", [new OrderLine(new ProductId("P001"), 2), new OrderLine(new ProductId("P001"), 3)]),
    // Order.Create("O005", "C003", [new OrderLine(new ProductId("P999"), 1)]),
    // Order.Create("O001", "C002", [new OrderLine(new ProductId("P003"), 1)]),
    // Order.Create("O006", "C003", [new OrderLine(new ProductId("P002"), 0)]),
    // Order.Create("O007", "C002", [new OrderLine(new ProductId("P002"), 3), new OrderLine(new ProductId("P003"), 2)]),
    // Order.Create("O002", "C002", [new OrderLine(new ProductId("P001"), 1)]),
    // Order.Create("O008", "C003", [new OrderLine(new ProductId("P001"), 1), new OrderLine(new ProductId("P001"), 2)])
];

var keyboardId = new ProductId("P001");
var monitorId = new ProductId("P002");
var mouseId = new ProductId("P003");

var stock = Stock.Create(new Dictionary<ProductId, StockItem>
{
    [keyboardId] = StockItem.Create(Product.Create(keyboardId, "Keyboard", 100), 10),
    [monitorId] = StockItem.Create(Product.Create(monitorId, "Monitor", 200), 5),
    [mouseId] = StockItem.Create(Product.Create(mouseId, "Mouse", 50), 8)
});

foreach (var order in orders) stock.ProcessOrder(order);

public class Stock
{
    private readonly List<Order> _orders = [];
    private readonly HashSet<string> _seenOrders = new();

    private Stock(Dictionary<ProductId, StockItem> items)
    {
        Items = items;
    }

    private Dictionary<ProductId, StockItem> Items { get; }

    public void ProcessOrder(Order order)
    {
        Console.WriteLine("...Processing order...");

        try
        {
            var isNewOrder = _seenOrders.Add(order.Id);
            if (!isNewOrder) throw new DuplicateException("Duplicate found");
            if (order.OrderLines.Count == 0)
                throw new InvalidOrderException("Empty order found");

            var availableQuantity = CheckAvailableQuantity(order.OrderLines);

            if (!availableQuantity)
                throw new InvalidOrderException("Insufficient quantity");

            foreach (var orderLine in order.OrderLines)
            {
                if (!Items.TryGetValue(orderLine.ProductId, out var stockItem))
                    throw new InvalidOrderException("Can't find product");

                stockItem.ReduceCount(orderLine.Quantity);
            }

            order.SetStatus(OrderStatus.Success);
            _orders.Add(order);

            WriteReport();
        }
        catch (DuplicateException ex)
        {
            order.SetStatus(OrderStatus.Duplicate);
            _orders.Add(order);
            Console.WriteLine($"Order processing problem {ex.Message}");
        }
        catch (InvalidOrderException ex)
        {
            order.SetStatus(OrderStatus.Failed);
            _orders.Add(order);
            Console.WriteLine($"Order processing problem {ex.Message}");
        }
        catch (Exception e)
        {
            _orders.Add(order);
            order.SetStatus(OrderStatus.Failed);
            Console.WriteLine($"Order processing problem {e.Message}");
        }

        Console.WriteLine("...Finished processing order...");
    }


    private void WriteReport()
    {
        Console.WriteLine($"Total orders processed: {_orders.Count}");
        Console.WriteLine($"Total orders duplicate: {_orders.Count(o => o.Status == OrderStatus.Duplicate)}");
    }


    private bool CheckAvailableQuantity(IEnumerable<OrderLine> orderLines)
    {
        var insufficientProductCount = orderLines
            .GroupBy(line => line.ProductId)
            .Count(group =>
            {
                if (group.Any(line => line.Quantity <= 0))
                    throw new InvalidOrderException("Quantity must be greater than zero");

                if (!Items.TryGetValue(group.Key, out var stockItem))
                    throw new InvalidOrderException($"Can't find stock item {group.Key.Value}.");

                var requestedQuantity = group.Sum(line => (long)line.Quantity);

                return requestedQuantity > stockItem.Count;
            });


        return insufficientProductCount == 0;
    }


    public static Stock Create(Dictionary<ProductId, StockItem> items)
    {
        return new Stock(items);
    }
}

public class StockItem
{
    private StockItem(Product product, int count)
    {
        Product = product;
        Count = count;
    }

    public Product Product { get; }
    public int Count { get; private set; }

    public void ReduceCount(int reduce)
    {
        if (reduce <= 0) throw new InvalidOperationException("You cant reduce negative value");
        if (Count - reduce < 0) throw new InvalidOperationException("Insufficient products in stock");

        Count -= reduce;
    }

    public static StockItem Create(Product product, int count)
    {
        return new StockItem(product, count);
    }
}


public class Order
{
    private Order(string id, string customerId, IReadOnlyList<OrderLine> orderLines)
    {
        Id = id;
        CustomerId = customerId;
        OrderLines = orderLines;
    }

    public string Id { get; init; }
    public string CustomerId { get; }
    public OrderStatus Status { get; private set; }

    public IReadOnlyList<OrderLine> OrderLines { get; }

    public void SetStatus(OrderStatus status)
    {
        Status = status;
    }

    public static Order Create(string id, string customerId, IReadOnlyList<OrderLine> products)
    {
        ArgumentNullException.ThrowIfNull(products);
        return new Order(id, customerId, products);
    }
}

public class Product
{
    private Product(ProductId id, string name, decimal price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    public ProductId Id { get; init; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }

    public static Product Create(ProductId id, string name, decimal price)
    {
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name cannot be empty", nameof(name));

        return new Product(id, name, price);
    }
}

public record ProductId(string Value);

public record OrderLine(ProductId ProductId, int Quantity);

public enum OrderStatus
{
    Pending,
    Success,
    Cancelled,
    Failed,
    Duplicate
}