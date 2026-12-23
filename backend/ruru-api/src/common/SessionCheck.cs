using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using ruru_api.model;

namespace ruru_api.common;

/// <summary>
/// Rejects a token whose account is gone or whose password has changed since it was issued.
/// Without this, a stolen token would keep working after a password reset. Costs one user lookup per request.
/// </summary>
public static class SessionCheck
{
    public const string StampClaim = "stamp";

    public static async Task ValidateAsync(TokenValidatedContext context)
    {
        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByIdAsync(context.Principal!.GetUserId().ToString());

        if (user is null || user.SecurityStamp != context.Principal!.FindFirst(StampClaim)?.Value)
        {
            context.Fail("The session has ended.");
        }
    }
}
