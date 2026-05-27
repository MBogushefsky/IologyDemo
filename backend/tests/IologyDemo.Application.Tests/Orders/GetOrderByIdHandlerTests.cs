using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Application.Orders.Queries.GetOrderById;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Tests.Orders;

public sealed class GetOrderByIdHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);

    private static async Task<(StubDbContext db, Order order, UserId customerId, UserId otherId)>
        SeedAsync()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        UserId customerId = UserId.New();
        UserId otherId = UserId.New();
        Order order = Order.Place(
            customerId,
            [new OrderLineRequest(ProductId.New(), "Widget", "WIDGET-1", Money.Create(10m, "USD").Value, 2)],
            Now).Value;
        db.Orders.Add(order);
        await db.SaveChangesAsync(CancellationToken.None);
        return (db, order, customerId, otherId);
    }

    [Fact]
    public async Task Customer_can_get_own_order()
    {
        var (db, order, customerId, _) = await SeedAsync();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(customerId);
        currentUser.Role.Returns(UserRole.Customer);
        GetOrderByIdHandler handler = new(db, currentUser);

        Result<OrderDto> result = await handler.Handle(new GetOrderByIdQuery(order.Id.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Id.Should().Be(order.Id.Value);
    }

    [Fact]
    public async Task Customer_cannot_see_someone_elses_order()
    {
        var (db, order, _, otherId) = await SeedAsync();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(otherId);
        currentUser.Role.Returns(UserRole.Customer);
        GetOrderByIdHandler handler = new(db, currentUser);

        Result<OrderDto> result = await handler.Handle(new GetOrderByIdQuery(order.Id.Value), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.NotFound");
    }

    [Fact]
    public async Task Admin_can_see_any_order()
    {
        var (db, order, _, otherId) = await SeedAsync();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(otherId);
        currentUser.Role.Returns(UserRole.Admin);
        GetOrderByIdHandler handler = new(db, currentUser);

        Result<OrderDto> result = await handler.Handle(new GetOrderByIdQuery(order.Id.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Unknown_id_returns_NotFound()
    {
        var (db, _, customerId, _) = await SeedAsync();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(customerId);
        currentUser.Role.Returns(UserRole.Customer);
        GetOrderByIdHandler handler = new(db, currentUser);

        Result<OrderDto> result = await handler.Handle(new GetOrderByIdQuery(Guid.NewGuid()), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.NotFound");
    }
}
