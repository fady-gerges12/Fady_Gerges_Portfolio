using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using MongoDB.Driver;
using Portfolio.Middleware;
using Portfolio.Services;
using Portfolio.Services.Implementations;
using Portfolio.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization();

builder.Services.AddMemoryCache();
builder.Services.AddHttpContextAccessor();

// Configure Localization
var supportedCultures = new[]
{
    new CultureInfo("en-US"),
    new CultureInfo("ar-EG")
};

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
    options.RequestCultureProviders = new List<IRequestCultureProvider>
    {
        new CookieRequestCultureProvider(),
        new QueryStringRequestCultureProvider(),
        new AcceptLanguageHeaderRequestCultureProvider()
    };
});

// Configure Native UTF-8 Unicode Encoding (prevents HTML entity escaping of Arabic characters)
builder.Services.AddSingleton<System.Text.Encodings.Web.HtmlEncoder>(
    System.Text.Encodings.Web.HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All));

// Configure MongoDB & Services
builder.Services.AddSingleton<IMongoDbContext, MongoDbContext>();
builder.Services.AddScoped<ISecurityLogger, SecurityLogger>();
builder.Services.AddScoped<IEmailNotificationService, EmailNotificationService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();
builder.Services.AddScoped<IVisitorTrackingService, VisitorTrackingService>();

// Configure Cookie Authentication
var adminSecret = builder.Configuration["ADMIN_ROUTE_SECRET"];
if (string.IsNullOrWhiteSpace(adminSecret))
{
    throw new InvalidOperationException("ADMIN_ROUTE_SECRET must be configured via appsettings.Development.json, user secrets, or environment variables.");
}

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = ".FadyPortfolio.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.LoginPath = $"/{adminSecret}/login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = $"/{adminSecret}/login";

        // Validate SecurityStamp on each authenticated request
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var securityStampClaim = context.Principal?.FindFirst("SecurityStamp")?.Value;
                var email = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

                if (string.IsNullOrEmpty(securityStampClaim) || string.IsNullOrEmpty(email))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync();
                    return;
                }

                try
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<IMongoDbContext>();
                    var user = await db.AdminUsers.Find(u => u.Email.ToLower() == email.ToLower()).FirstOrDefaultAsync();

                    if (user == null || user.SecurityStamp != securityStampClaim)
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync();
                    }
                }
                catch
                {
                    // If DB is momentarily reconnecting, do not throw unhandled exception
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Administrator"));
});

// Global Antiforgery configuration
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseMiddleware<SecurityHeadersMiddleware>();

app.UseStaticFiles();

// Request Localization
var locOptions = app.Services.GetRequiredService<Microsoft.Extensions.Options.IOptions<RequestLocalizationOptions>>().Value;
app.UseRequestLocalization(locOptions);

// Admin Route Obfuscation & Protection
app.UseMiddleware<AdminRouteMaskingMiddleware>();

app.UseRouting();

// Track visits after routing is identified
app.UseMiddleware<VisitorTrackerMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "admin_secret",
    pattern: $"{adminSecret}/{{action=Dashboard}}/{{id?}}",
    defaults: new { controller = "Admin" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Execute database initialization & seeding
await DbInitializer.InitializeAsync(app.Services);

app.Run();
