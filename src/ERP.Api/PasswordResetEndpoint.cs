using ERP.Platform.Users;
using Microsoft.AspNetCore.RateLimiting;

namespace ERP.Api;

// Self-service "forgot password" for customer-org users, now that real email exists
// to deliver the link through (see ERP.Platform.Email) — UsersController.ResetPassword
// (admin-assisted) still exists for a locked-out user who can't reach their own inbox,
// but this is the path most people should use. Both endpoints are unauthenticated by
// necessity (a locked-out user has no token) and rate-limited the same way login is,
// for the same reason: request always answers the same regardless of whether the
// email exists, to avoid doubling as an enumeration oracle.
public static class PasswordResetEndpoint
{
    public static void MapPasswordResetEndpoint(this WebApplication app)
    {
        app.MapPost("/api/password-reset/request", async (
            IUserService userService,
            PasswordResetRequestBody request,
            CancellationToken cancellationToken) =>
        {
            await userService.RequestPasswordReset(request.Email, cancellationToken);
            return Results.Ok(new { message = "If that email address has an account, we've sent a password reset link." });
        }).RequireRateLimiting("AuthEndpoints");

        app.MapPost("/api/password-reset/confirm", async (
            IUserService userService,
            PasswordResetConfirmBody request,
            CancellationToken cancellationToken) =>
        {
            var succeeded = await userService.ResetPasswordWithToken(request.Email, request.Token, request.NewPassword, cancellationToken);
            return succeeded
                ? Results.Ok(new { message = "Password reset. You can now sign in." })
                : Results.Json(new { error = "This reset link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);
        }).RequireRateLimiting("AuthEndpoints");
    }
}

public record PasswordResetRequestBody(string Email);
public record PasswordResetConfirmBody(string Email, string Token, string NewPassword);
