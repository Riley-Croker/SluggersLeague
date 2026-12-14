using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SluggersLeague.Accounts;

namespace SluggersLeague.Controllers;

public sealed class SignInForm
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

/// <summary>Editor sign-in and sign-out. Viewing the site never needs an account.</summary>
[Route("account")]
public class AccountController(EditorAccounts accounts) : Controller
{
    [HttpGet("sign-in")]
    public IActionResult SignIn(string? returnUrl) => View(new SignInForm { ReturnUrl = returnUrl });

    [HttpPost("sign-in")]
    [EnableRateLimiting(RateLimits.SignIn)]
    public async Task<IActionResult> SignIn(SignInForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View(form);

        var editor = await accounts.SignInAsync(form.Email, form.Password, ct);
        if (editor is null)
        {
            // One message for every failure, so it doesn't reveal which emails have accounts.
            ModelState.AddModelError("", "That email and password don't match an editor account.");
            form.Password = "";
            return View(form);
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, editor.UserId),
            new Claim(ClaimTypes.Name, editor.Name),
            new Claim(ClaimTypes.Email, editor.Email),
            new Claim(ClaimTypes.Role, editor.Role.ToString()),
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });

        // Only follow a return address on this site, never one pointing elsewhere.
        return Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl) : RedirectToAction("Index", "Schedule");
    }

    [HttpPost("sign-out")]
    public async Task<IActionResult> SignOut(CancellationToken ct)
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}

public static class RateLimits
{
    /// <summary>Sign-in attempts: 10 a minute per IP address, to slow password guessing.</summary>
    public const string SignIn = "sign-in";
}
