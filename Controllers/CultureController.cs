using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace Portfolio.Controllers;

public class CultureController : Controller
{
    [HttpPost]
    [HttpGet]
    public IActionResult SetCulture(string culture, string returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(culture))
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions 
                { 
                    Expires = DateTimeOffset.UtcNow.AddYears(1), 
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    HttpOnly = false // Required for client reading if needed
                }
            );
        }

        if (Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }
}
