using ERP.Platform.Staff;
using Microsoft.AspNetCore.RateLimiting;

namespace ERP.Api;

// Staff-side mirror of PasswordResetEndpoint — same reasoning throughout.
public static class AdminPasswordResetEndpoint
{
    public static void MapAdminPasswordResetEndpoint(this WebApplication app)
    {
        app.MapPost("/api/admin/password-reset/request", async (
            IPlatformStaffUserService staffUserService,
            PasswordResetRequestBody request,
            CancellationToken cancellationToken) =>
        {
            await staffUserService.RequestPasswordReset(request.Email, cancellationToken);
            return Results.Ok(new { message = "If that email address has a staff account, we've sent a password reset link." });
        }).RequireRateLimiting("AuthEndpoints");

        app.MapPost("/api/admin/password-reset/confirm", async (
            IPlatformStaffUserService staffUserService,
            PasswordResetConfirmBody request,
            CancellationToken cancellationToken) =>
        {
            var succeeded = await staffUserService.ResetPasswordWithToken(request.Email, request.Token, request.NewPassword, cancellationToken);
            return succeeded
                ? Results.Ok(new { message = "Password reset. You can now sign in." })
                : Results.Json(new { error = "This reset link is invalid or has expired." }, statusCode: StatusCodes.Status400BadRequest);
        }).RequireRateLimiting("AuthEndpoints");
    }
}
