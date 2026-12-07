using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Models.ViewModels.Admin;
using Portfolio.Services.Interfaces;

namespace Portfolio.Controllers;

public class AccountController : Controller
{
    private readonly IAuthService _authService;
    private readonly IConfiguration _config;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        IAuthService authService,
        IConfiguration config,
        ILogger<AccountController> logger)
    {
        _authService = authService;
        _config = config;
        _logger = logger;
    }

    private string AdminSecret
    {
        get
        {
            var secret = _config["ADMIN_ROUTE_SECRET"];
            if (string.IsNullOrWhiteSpace(secret))
                throw new InvalidOperationException("ADMIN_ROUTE_SECRET must be configured.");
            return secret;
        }
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return Redirect($"/{AdminSecret}/dashboard");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        var userAgent = Request.Headers.UserAgent.ToString();

        var (success, error, user) = await _authService.ValidateUserAsync(model.Email, model.Password, ip, userAgent);

        if (!success || user == null)
        {
            ModelState.AddModelError(string.Empty, error);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new("SecurityStamp", user.SecurityStamp),
            new(ClaimTypes.Role, "Administrator")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        var authProperties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return Redirect($"/{AdminSecret}/dashboard");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromForm] ChangePasswordViewModel model)
    {
        var adminSecret = AdminSecret;

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Validation failed. Please check password rules.";
            return Redirect($"/{adminSecret}/settings");
        }

        var email = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email))
        {
            await HttpContext.SignOutAsync();
            return Redirect($"/{adminSecret}/login");
        }

        var (success, error) = await _authService.ChangePasswordAsync(email, model.CurrentPassword, model.NewPassword);
        if (!success)
        {
            TempData["ErrorMessage"] = error;
            return Redirect($"/{adminSecret}/settings");
        }

        // Sign out to enforce re-login with new password & new SecurityStamp
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SuccessMessage"] = "Password changed successfully. Please log in with your new credentials.";
        return Redirect($"/{adminSecret}/login");
    }
}
