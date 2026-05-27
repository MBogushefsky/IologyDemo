using IologyDemo.Api.Extensions;
using IologyDemo.Application.Products.Commands.AdjustProductStock;
using IologyDemo.Application.Products.Commands.ChangeProductPrice;
using IologyDemo.Application.Products.Commands.CreateProduct;
using IologyDemo.Application.Products.Commands.UpdateProduct;
using IologyDemo.Application.Products.Queries.GetProductById;
using IologyDemo.Application.Products.Queries.ListProducts;
using IologyDemo.Domain.Products;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IologyDemo.Api.Controllers;

[ApiController]
[Route("api/products")]
[Produces("application/json")]
public sealed class ProductsController(ISender mediator) : ControllerBase
{
    private readonly ISender _mediator = mediator;

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null,
        [FromQuery] ProductCategory? category = null,
        [FromQuery] bool? inStockOnly = null,
        [FromQuery] ProductSort sort = ProductSort.NameAsc,
        CancellationToken cancellationToken = default)
    {
        var query = new ListProductsQuery(page, pageSize, search, category, inStockOnly, sort);
        var result = await _mediator.Send(query, cancellationToken).ConfigureAwait(false);
        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetProductByIdQuery(id), cancellationToken).ConfigureAwait(false);
        return result.ToActionResult(this);
    }

    [HttpPost]
    [Authorize(Roles = AuthRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return result.ToActionResult(this, p => CreatedAtAction(nameof(GetById), new { id = p.Id }, p));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AuthRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateProductRequest body,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);
        var command = new UpdateProductCommand(id, body.Name, body.Description, body.Category);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return result.ToActionResult(this);
    }

    [HttpPatch("{id:guid}/price")]
    [Authorize(Roles = AuthRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangePrice(
        Guid id,
        [FromBody] ChangePriceRequest body,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);
        var command = new ChangeProductPriceCommand(id, body.Amount, body.Currency);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return result.ToActionResult(this);
    }

    [HttpPatch("{id:guid}/stock")]
    [Authorize(Roles = AuthRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AdjustStock(
        Guid id,
        [FromBody] AdjustStockRequest body,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(body);
        var command = new AdjustProductStockCommand(id, body.Delta);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        return result.ToActionResult(this);
    }

    public sealed record UpdateProductRequest(
        [property: System.Text.Json.Serialization.JsonRequired] string Name,
        string? Description,
        [property: System.Text.Json.Serialization.JsonRequired] ProductCategory Category);

    public sealed record ChangePriceRequest(
        [property: System.Text.Json.Serialization.JsonRequired] decimal Amount,
        [property: System.Text.Json.Serialization.JsonRequired] string Currency);

    public sealed record AdjustStockRequest(
        [property: System.Text.Json.Serialization.JsonRequired] int Delta);
}
