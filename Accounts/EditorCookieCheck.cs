using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SluggersLeague.Data;
using SluggersLeague.Data.Entities;

namespace SluggersLeague.Accounts;

/// <summary>
/// Checks a signed-in editor against the editors table on every request. A cookie lasts up
/// to 30 days and, on its own, nothing would end it early: removing someone from the editors
/// table would leave them able to edit until it expired. With this check, removing them signs
/// them out on their next click, and a changed role (editor ↔ admin) applies straight away.
/// Only editors have the cookie, so public visitors never cost a query.
/// </summary>
public static class EditorCookieCheck
{
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var db = context.HttpContext.RequestServices.GetRequiredService<SluggersDbContext>();
        var role = userId is null
            ? null
            : await db.Editors.AsNoTracking().Where(e => e.UserId == userId)
                .Select(e => (EditorRole?)e.Role).FirstOrDefaultAsync(context.HttpContext.RequestAborted);

        if (role is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        var identity = (ClaimsIdentity)context.Principal!.Identity!;
        var cookieRole = identity.FindFirst(ClaimTypes.Role);
        if (cookieRole?.Value != role.ToString())
        {
            if (cookieRole is not null) identity.RemoveClaim(cookieRole);
            identity.AddClaim(new Claim(ClaimTypes.Role, role.ToString()!));
            context.ShouldRenew = true; // write the corrected role back into the cookie
        }
    }
}
