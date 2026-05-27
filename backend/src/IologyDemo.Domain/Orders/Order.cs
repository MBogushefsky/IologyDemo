using IologyDemo.Domain.Common;
using IologyDemo.Domain.Orders.DomainEvents;
using IologyDemo.Domain.Orders.Errors;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Orders;

public sealed class Order : AggregateRoot<OrderId>
{
    public const int CancellationReasonMaxLength = 500;

    private readonly List<OrderItem> _items = [];

    private Order(
        OrderId id,
        UserId customerId,
        string currency,
        DateTimeOffset createdAtUtc) : base(id)
    {
        CustomerId = customerId;
        Currency = currency;
        Status = OrderStatus.Pending;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public UserId CustomerId { get; private set; }
    public string Currency { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public DateTimeOffset? ShippedAtUtc { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public string? CancellationReason { get; private set; }

    // Optimistic concurrency token — see Product.RowVersion for the same pattern.
    public byte[]? RowVersion { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    public Money Total
    {
        get
        {
            var running = Money.Zero(Currency);
            foreach (OrderItem item in _items)
            {
                running = running.Add(item.LineTotal).Value;
            }
            return running;
        }
    }

    public static Result<Order> Place(
        UserId customerId,
        IReadOnlyList<OrderLineRequest> lines,
        DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
        {
            return OrderErrors.Empty;
        }

        string? currency = null;
        foreach (OrderLineRequest line in lines)
        {
            if (line is null)
            {
                return Error.NullValue;
            }
            if (line.Quantity <= 0)
            {
                return OrderErrors.InvalidQuantity;
            }
            currency ??= line.UnitPriceSnapshot.Currency;
            if (line.UnitPriceSnapshot.Currency != currency)
            {
                return OrderErrors.CurrencyMismatch;
            }
        }

        var order = new Order(OrderId.New(), customerId, currency!, nowUtc);
        foreach (OrderLineRequest line in lines)
        {
            order._items.Add(OrderItem.Create(
                line.ProductId,
                line.ProductNameSnapshot,
                line.SkuSnapshot,
                line.UnitPriceSnapshot,
                line.Quantity));
        }

        order.RaiseDomainEvent(new OrderPlacedEvent(
            order.Id, customerId, order.Total.Amount, order.Currency, nowUtc));
        return order;
    }

    public Result Confirm(DateTimeOffset nowUtc)
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Failure(OrderErrors.InvalidTransition);
        }
        Status = OrderStatus.Confirmed;
        UpdatedAtUtc = nowUtc;
        RaiseDomainEvent(new OrderConfirmedEvent(Id, nowUtc));
        return Result.Success();
    }

    public Result Ship(DateTimeOffset nowUtc)
    {
        if (Status != OrderStatus.Confirmed)
        {
            return Result.Failure(OrderErrors.InvalidTransition);
        }
        Status = OrderStatus.Shipped;
        ShippedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        RaiseDomainEvent(new OrderShippedEvent(Id, nowUtc));
        return Result.Success();
    }

    public Result MarkDelivered(DateTimeOffset nowUtc)
    {
        if (Status != OrderStatus.Shipped)
        {
            return Result.Failure(OrderErrors.InvalidTransition);
        }
        Status = OrderStatus.Delivered;
        DeliveredAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
        return Result.Success();
    }

    public Result Cancel(string? reason, DateTimeOffset nowUtc)
    {
        if (Status == OrderStatus.Shipped || Status == OrderStatus.Delivered || Status == OrderStatus.Cancelled)
        {
            return Result.Failure(OrderErrors.InvalidTransition);
        }
        string normalizedReason = (reason ?? string.Empty).Trim();
        if (normalizedReason.Length > CancellationReasonMaxLength)
        {
            normalizedReason = normalizedReason[..CancellationReasonMaxLength];
        }
        Status = OrderStatus.Cancelled;
        CancelledAtUtc = nowUtc;
        CancellationReason = normalizedReason;
        UpdatedAtUtc = nowUtc;
        RaiseDomainEvent(new OrderCancelledEvent(Id, normalizedReason, nowUtc));
        return Result.Success();
    }

    private Order() : base(default)
    {
        Currency = null!;
    }
}

public sealed record OrderLineRequest(
    ProductId ProductId,
    string ProductNameSnapshot,
    string SkuSnapshot,
    Money UnitPriceSnapshot,
    int Quantity);
