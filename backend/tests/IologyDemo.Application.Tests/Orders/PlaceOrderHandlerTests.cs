using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Commands.PlaceOrder;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Application.Tests.TestHelpers;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Users;

namespace IologyDemo.Application.Tests.Orders;

public sealed class PlaceOrderHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 25, 12, 0, 0, TimeSpan.Zero);
    private static readonly UserId CustomerId = UserId.New();

    private static async Task<(PlaceOrderHandler handler, StubDbContext db, Guid widgetId, Guid gadgetId)>
        SeedAsync(int widgetStock = 100, int gadgetStock = 50, string gadgetCurrency = "USD")
    {
        StubDbContext db = StubDbContext.NewInMemory();
        Product widget = Product.Create(
            Sku.Create("WIDGET").Value, "Widget", "w",
            Money.Create(10m, "USD").Value, widgetStock, ProductCategory.General, Now).Value;
        Product gadget = Product.Create(
            Sku.Create("GADGET").Value, "Gadget", "g",
            Money.Create(20m, gadgetCurrency).Value, gadgetStock, ProductCategory.General, Now).Value;
        db.Products.Add(widget);
        db.Products.Add(gadget);
        await db.SaveChangesAsync(CancellationToken.None);

        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns(CustomerId);
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);

        return (new PlaceOrderHandler(db, currentUser, clock), db, widget.Id.Value, gadget.Id.Value);
    }

    [Fact]
    public async Task Happy_path_creates_order_with_total_and_decrements_stock()
    {
        var (handler, db, widgetId, gadgetId) = await SeedAsync();
        PlaceOrderCommand command = new([new(widgetId, 3), new(gadgetId, 2)]);

        Result<OrderDto> result = await handler.Handle(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalAmount.Should().Be(70m);
        result.Value.Items.Should().HaveCount(2);
        Product widget = await db.Products.FirstAsync(p => p.Id.Value == widgetId, CancellationToken.None);
        widget.StockOnHand.Should().Be(97);
    }

    [Fact]
    public async Task Missing_product_returns_NotFound()
    {
        var (handler, _, _, _) = await SeedAsync();
        PlaceOrderCommand command = new([new(Guid.NewGuid(), 1)]);

        Result<OrderDto> result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.NotFound");
    }

    [Fact]
    public async Task Insufficient_stock_returns_409_style_error()
    {
        var (handler, _, widgetId, _) = await SeedAsync(widgetStock: 2);
        PlaceOrderCommand command = new([new(widgetId, 5)]);

        Result<OrderDto> result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Product.InsufficientStock");
    }

    [Fact]
    public async Task Mixed_currency_lines_return_CurrencyMismatch()
    {
        var (handler, _, widgetId, gadgetId) = await SeedAsync(gadgetCurrency: "EUR");
        PlaceOrderCommand command = new([new(widgetId, 1), new(gadgetId, 1)]);

        Result<OrderDto> result = await handler.Handle(command, CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Order.CurrencyMismatch");
    }

    [Fact]
    public async Task Anonymous_caller_is_rejected()
    {
        StubDbContext db = StubDbContext.NewInMemory();
        ICurrentUser currentUser = Substitute.For<ICurrentUser>();
        currentUser.UserId.Returns((UserId?)null);
        IDateTime clock = Substitute.For<IDateTime>();
        clock.UtcNow.Returns(Now);
        PlaceOrderHandler handler = new(db, currentUser, clock);

        Result<OrderDto> result = await handler.Handle(
            new PlaceOrderCommand([new(Guid.NewGuid(), 1)]),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.NotFound");
    }
}
