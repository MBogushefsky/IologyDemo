using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Orders.Errors;

public static class OrderErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Order.NotFound", "Order was not found.");

    public static readonly Error Empty =
        Error.Validation("Order.Empty", "An order must contain at least one item.");

    public static readonly Error CurrencyMismatch =
        Error.Conflict("Order.CurrencyMismatch", "All order items must share the same currency.");

    public static readonly Error InvalidQuantity =
        Error.Validation("Order.InvalidQuantity", "Item quantity must be greater than zero.");

    public static readonly Error InvalidTransition =
        Error.Conflict("Order.InvalidTransition", "Requested status transition is not allowed from the current state.");
}
