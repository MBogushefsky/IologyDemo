using IologyDemo.Api.Extensions;
using IologyDemo.Api.Filters;
using IologyDemo.Application.Users.Commands.LoginUser;
using IologyDemo.Application.Users.Commands.Logout;
using IologyDemo.Application.Users.Commands.RefreshToken;
using IologyDemo.Application.Users.Commands.RegisterUser;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Logging;

namespace IologyDemo.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
[EnableRateLimiting("auth")]
[NoStoreCache]
[ProducesResponseType(StatusCodes.Status429TooManyRequests)]
public sealed class AuthController(ISender mediator, ILogger<AuthController> logger) : ControllerBase
{
    private readonly ISender _mediator = mediator;
    private readonly ILogger<AuthController> _logger = logger;

    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterUserCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        AuditLogger.LogAuthEvent(_logger, "Register", command.Email, result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        return result.ToActionResult(this);
    }

    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Login(
        [FromBody] LoginUserCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        AuditLogger.LogAuthEvent(_logger, "Login", command.Email, result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        return result.ToActionResult(this);
    }

    [HttpPost("refresh")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        AuditLogger.LogAuthEvent(_logger, "Refresh", subject: null, result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        return result.ToActionResult(this);
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken).ConfigureAwait(false);
        AuditLogger.LogAuthEvent(_logger, "Logout", subject: null, result.IsSuccess, result.IsFailure ? result.Error.Code : null);
        return result.ToActionResult(this);
    }
}

