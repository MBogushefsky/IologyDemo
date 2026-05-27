using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Orders.DomainEvents;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;

namespace IologyDemo.Domain.Tests.Orders;

public sealed class OrderTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static OrderLineRequest Line(decimal unit = 10m, int qty = 2, string currency = "USD") =>
        new(
            ProductId.New(),
            "Widget",
            "WIDGET-1",
            Money.Create(unit, currency).Value,
            qty);

    [Fact]
    public void Place_Empty_Fails()
    {
        Result<Order> result = Order.Place(UserId.New(), [], Now);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.Empty");
    }

    [Fact]
    public void Place_NonPositiveQuantity_Fails()
    {
        Result<Order> result = Order.Place(UserId.New(), [Line(qty: 0)], Now);

        result.Error.Code.Should().Be("Order.InvalidQuantity");
    }

    [Fact]
    public void Place_MixedCurrencies_Fails()
    {
        Result<Order> result = Order.Place(
            UserId.New(),
            [Line(currency: "USD"), Line(currency: "EUR")],
            Now);

        result.Error.Code.Should().Be("Order.CurrencyMismatch");
    }

    [Fact]
    public void Place_Valid_ComputesTotalAndRaisesPlacedEvent()
    {
        Result<Order> result = Order.Place(UserId.New(), [Line(unit: 10m, qty: 2), Line(unit: 5m, qty: 3)], Now);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(OrderStatus.Pending);
        result.Value.Total.Amount.Should().Be(35m);
        result.Value.Total.Currency.Should().Be("USD");
        result.Value.DomainEvents.OfType<OrderPlacedEvent>().Should().ContainSingle();
    }

    [Fact]
    public void Confirm_FromPending_Succeeds()
    {
        Order order = Order.Place(UserId.New(), [Line()], Now).Value;

        Result confirmed = order.Confirm(Now.AddMinutes(1));

        confirmed.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Confirmed);
        order.DomainEvents.OfType<OrderConfirmedEvent>().Should().ContainSingle();
    }

    [Fact]
    public void Confirm_FromOtherState_Fails()
    {
        Order order = Order.Place(UserId.New(), [Line()], Now).Value;
        order.Confirm(Now.AddMinutes(1));

        order.Confirm(Now.AddMinutes(2)).Error.Code.Should().Be("Order.InvalidTransition");
    }

    [Fact]
    public void Ship_RequiresConfirmed()
    {
        Order order = Order.Place(UserId.New(), [Line()], Now).Value;

        order.Ship(Now).Error.Code.Should().Be("Order.InvalidTransition");

        order.Confirm(Now.AddMinutes(1));
        Result shipped = order.Ship(Now.AddMinutes(2));

        shipped.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Shipped);
        order.ShippedAtUtc.Should().Be(Now.AddMinutes(2));
        order.DomainEvents.OfType<OrderShippedEvent>().Should().ContainSingle();
    }

    [Fact]
    public void MarkDelivered_RequiresShipped()
    {
        Order order = Order.Place(UserId.New(), [Line()], Now).Value;
        order.Confirm(Now);

        order.MarkDelivered(Now).Error.Code.Should().Be("Order.InvalidTransition");

        order.Ship(Now);
        Result delivered = order.MarkDelivered(Now.AddDays(1));

        delivered.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Delivered);
        order.DeliveredAtUtc.Should().Be(Now.AddDays(1));
    }

    [Fact]
    public void Cancel_FromShippedOrDelivered_Fails()
    {
        Order shipped = Order.Place(UserId.New(), [Line()], Now).Value;
        shipped.Confirm(Now);
        shipped.Ship(Now);

        shipped.Cancel("changed mind", Now).Error.Code.Should().Be("Order.InvalidTransition");
    }

    [Fact]
    public void Cancel_FromPending_Succeeds()
    {
        Order order = Order.Place(UserId.New(), [Line()], Now).Value;

        Result cancelled = order.Cancel("oops", Now.AddMinutes(1));

        cancelled.IsSuccess.Should().BeTrue();
        order.Status.Should().Be(OrderStatus.Cancelled);
        order.CancellationReason.Should().Be("oops");
        order.DomainEvents.OfType<OrderCancelledEvent>().Should().ContainSingle();
    }

    [Fact]
    public void Cancel_TruncatesLongReason()
    {
        Order order = Order.Place(UserId.New(), [Line()], Now).Value;
        string huge = new('x', Order.CancellationReasonMaxLength + 50);

        order.Cancel(huge, Now);

        order.CancellationReason!.Length.Should().Be(Order.CancellationReasonMaxLength);
    }
}
