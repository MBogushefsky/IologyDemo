using IologyDemo.Domain.Orders;

namespace IologyDemo.Application.Orders.Dtos;

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductNameSnapshot,
    string SkuSnapshot,
    decimal UnitPriceAmount,
    string Currency,
    int Quantity,
    decimal LineTotalAmount);

public sealed record OrderDto(
    Guid Id,
    Guid CustomerId,
    string Currency,
    OrderStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? ShippedAtUtc,
    DateTimeOffset? DeliveredAtUtc,
    DateTimeOffset? CancelledAtUtc,
    string? CancellationReason,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto FromDomain(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);
        IReadOnlyList<OrderItemDto> items = order.Items.Select(i => new OrderItemDto(
            i.Id,
            i.ProductId.Value,
            i.ProductNameSnapshot,
            i.SkuSnapshot,
            i.UnitPriceSnapshot.Amount,
            i.UnitPriceSnapshot.Currency,
            i.Quantity,
            i.LineTotal.Amount)).ToList();

        return new OrderDto(
            order.Id.Value, order.CustomerId.Value, order.Currency, order.Status,
            order.Total.Amount,
            order.CreatedAtUtc, order.UpdatedAtUtc,
            order.ShippedAtUtc, order.DeliveredAtUtc, order.CancelledAtUtc,
            order.CancellationReason,
            items);
    }
}
