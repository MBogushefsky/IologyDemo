using IologyDemo.Domain.Common;

namespace IologyDemo.Domain.Users.Errors;

public static class UserErrors
{
    public static readonly Error EmailAlreadyInUse =
        Error.Conflict("User.EmailAlreadyInUse", "A user with that email already exists.");

    public static readonly Error NotFound =
        Error.NotFound("User.NotFound", "User was not found.");

    public static readonly Error Disabled =
        Error.Forbidden("User.Disabled", "User account is disabled.");

    public static readonly Error InvalidCredentials =
        Error.Unauthorized("User.InvalidCredentials", "Email or password is incorrect.");

    public static readonly Error LockedOut =
        Error.Forbidden("User.LockedOut", "Account is temporarily locked due to repeated failed logins.");

    public static readonly Error RefreshTokenNotFound =
        Error.NotFound("User.RefreshTokenNotFound", "Refresh token was not found.");

    public static readonly Error RefreshTokenInactive =
        Error.Unauthorized("User.RefreshTokenInactive", "Refresh token is expired or has been revoked.");
}
