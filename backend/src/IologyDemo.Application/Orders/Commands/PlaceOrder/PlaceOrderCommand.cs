using FluentValidation;
using IologyDemo.Application.Common.Abstractions;
using IologyDemo.Application.Orders.Dtos;
using IologyDemo.Domain.Orders;
using IologyDemo.Domain.Products;
using IologyDemo.Domain.Products.Errors;
using IologyDemo.Domain.Users.Errors;
using Microsoft.EntityFrameworkCore;

namespace IologyDemo.Application.Orders.Commands.PlaceOrder;

public sealed record PlaceOrderLine(Guid ProductId, int Quantity);

public sealed record PlaceOrderCommand(IReadOnlyList<PlaceOrderLine> Lines) : IRequest<Result<OrderDto>>;

public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrderCommand>
{
    public PlaceOrderValidator()
    {
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class PlaceOrderHandler(
    IApplicationDbContext db,
    ICurrentUser currentUser,
    IDateTime dateTime) : IRequestHandler<PlaceOrderCommand, Result<OrderDto>>
{
    private readonly IApplicationDbContext _db = db;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IDateTime _dateTime = dateTime;

    public async Task<Result<OrderDto>> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_currentUser.UserId is not { } customerId)
        {
            return UserErrors.NotFound;
        }

        List<ProductId> productIds = request.Lines
            .Select(l => new ProductId(l.ProductId))
            .Distinct()
            .ToList();

        List<Product> products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        if (products.Count != productIds.Count)
        {
            return ProductErrors.NotFound;
        }

        Dictionary<Guid, Product> byId = products.ToDictionary(p => p.Id.Value);
        DateTimeOffset now = _dateTime.UtcNow;

        List<OrderLineRequest> orderLines = [];
        foreach (PlaceOrderLine line in request.Lines)
        {
            Product product = byId[line.ProductId];
            Result decrease = product.DecreaseStock(line.Quantity, now);
            if (decrease.IsFailure) return decrease.Error;

            orderLines.Add(new OrderLineRequest(
                product.Id, product.Name, product.Sku.Value, product.Price, line.Quantity));
        }

        Result<Order> orderResult = Order.Place(customerId, orderLines, now);
        if (orderResult.IsFailure) return orderResult.Error;

        _db.Orders.Add(orderResult.Value);
        await _db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return OrderDto.FromDomain(orderResult.Value);
    }
}
