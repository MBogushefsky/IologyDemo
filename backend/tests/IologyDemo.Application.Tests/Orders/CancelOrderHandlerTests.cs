using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Commands.CancelOrder;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Tests.Orders;

public sealed class CancelOrderHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(CancelOrderHandler handler, StubDbContext db, Order order, UserId customerId)>
        SeedOrder(Action<Order>? extra = null, UserRole role = UserRole.Customer, UserId? caller = null)
    {
        StubDbContext db = StubDbContext.NewInMemory();
        UserId customerId = UserId.New();
        Order order = Order.Place(
            customerId,
            [new OrderLineRequest(ProductId.New(), "Widget", "WIDGET-1", Money.Create(10m, "USD").Value, 2)],
            Now).Value;
        extra?.Invoke(order);
        db.Orders.Add(order);
        await db.SaveChangesAsync(CancellationToken.None);

        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(caller ?? customerId);
        currentUser.Role.Returns(role);
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        return (new CancelOrderHandler(db, currentUser, clock), db, order, customerId);
    }

    [Fact]
    public async Task Customer_cancels_own_pending_order_succeeds()
    {
        var (handler, _, order, _) = await SeedOrder();

        Result<OrderDto> result = await handler.Handle(
            new CancelOrderCommand(order.Id.Value, "out of budget"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(OrderStatus.Cancelled);
        result.Value.CancellationReason.Should().Be("out of budget");
    }

    [Fact]
    public async Task Customer_cancelling_someone_elses_order_returns_NotFound()
    {
        UserId otherCustomer = UserId.New();
        var (handler, _, order, _) = await SeedOrder(caller: otherCustomer);

        Result<OrderDto> result = await handler.Handle(
            new CancelOrderCommand(order.Id.Value, "mine!"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    public async Task Admin_can_cancel_any_order()
    {
        UserId adminId = UserId.New();
        var (handler, _, order, _) = await SeedOrder(role: UserRole.Admin, caller: adminId);

        Result<OrderDto> result = await handler.Handle(
            new CancelOrderCommand(order.Id.Value, "fraud"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Status.Should().Be(OrderStatus.Cancelled);
    }

    [Fact]
    public async Task Cancel_shipped_order_returns_InvalidTransition()
    {
        var (handler, _, order, _) = await SeedOrder(o =>
        {
            o.Confirm(Now);
            o.Ship(Now);
        });

        Result<OrderDto> result = await handler.Handle(
            new CancelOrderCommand(order.Id.Value, null), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.InvalidTransition");
    }

    [Fact]
    public async Task Unknown_order_returns_NotFound()
    {
        var (handler, _, _, _) = await SeedOrder();

        Result<OrderDto> result = await handler.Handle(
            new CancelOrderCommand(Guid.NewGuid(), null), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.NotFound");
    }
}
