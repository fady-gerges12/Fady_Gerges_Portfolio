using System.Diagnostics;
using Ganss.Xss;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using MongoDB.Driver;
using Portfolio.Models;
using Portfolio.Models.Domain;
using Portfolio.Models.ViewModels.Public;
using Portfolio.Services.Interfaces;

namespace Portfolio.Controllers;

public class HomeController : Controller
{
    private readonly IMongoDbContext _db;
    private readonly IEmailNotificationService _emailService;
    private readonly IMemoryCache _cache;
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        IMongoDbContext db,
        IEmailNotificationService emailService,
        IMemoryCache cache,
        ILogger<HomeController> logger)
    {
        _db = db;
        _emailService = emailService;
        _cache = cache;
        _logger = logger;
    }

    private async Task<HomeViewModel> BuildPublicViewModelAsync()
    {
        var settings = await _db.Settings.Find(_ => true).FirstOrDefaultAsync() ?? new PortfolioSettings();

        var skills = await _db.Skills
            .Find(s => s.IsVisible)
            .SortBy(s => s.DisplayOrder)
            .ToListAsync();

        var skillCategories = skills.Select(s => s.Category).Distinct().ToList();

        var projects = await _db.Projects
            .Find(p => p.IsPublished)
            .SortBy(p => p.DisplayOrder)
            .ToListAsync();

        var projectCategories = projects.Select(p => p.Category).Distinct().ToList();

        var certificates = await _db.Certificates
            .Find(c => c.IsVisible)
            .SortBy(c => c.DisplayOrder)
            .ToListAsync();

        var socialLinks = await _db.SocialLinks
            .Find(s => s.IsActive)
            .SortBy(s => s.DisplayOrder)
            .ToListAsync();

        var cvFilter = Builders<CvDocument>.Filter.And(
            Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true),
            Builders<CvDocument>.Filter.Or(
                Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "CV"),
                Builders<CvDocument>.Filter.Exists("documentType", false)
            )
        );
        var cv = await _db.CvDocuments
            .Find(cvFilter)
            .SortByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        var resumeFilter = Builders<CvDocument>.Filter.And(
            Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true),
            Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "Resume")
        );
        var resume = await _db.CvDocuments
            .Find(resumeFilter)
            .SortByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        return new HomeViewModel
        {
            Settings = settings,
            Skills = skills,
            SkillCategories = skillCategories,
            Projects = projects,
            ProjectCategories = projectCategories,
            Certificates = certificates,
            SocialLinks = socialLinks,
            CurrentCv = cv,
            CurrentResume = resume,
            CurrentCulture = "en"
        };
    }

    public async Task<IActionResult> Index()
    {
        var vm = await BuildPublicViewModelAsync();
        return View(vm);
    }

    [Route("info")]
    public async Task<IActionResult> Info()
    {
        var vm = await BuildPublicViewModelAsync();
        return View(vm);
    }

    [Route("contact")]
    public async Task<IActionResult> Contact()
    {
        var vm = await BuildPublicViewModelAsync();
        return View(vm);
    }

    [Route("project/{slug}")]
    [Route("projects/{slug}")]
    public async Task<IActionResult> ProjectDetails(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return NotFound();

        var project = await _db.Projects
            .Find(p => p.Slug.ToLower() == slug.ToLower() && p.IsPublished)
            .FirstOrDefaultAsync();

        if (project == null) return NotFound();

        var related = await _db.Projects
            .Find(p => p.Id != project.Id && p.Category == project.Category && p.IsPublished)
            .Limit(3)
            .ToListAsync();

        var vm = new ProjectDetailsViewModel
        {
            Project = project,
            RelatedProjects = related,
            CurrentCulture = "en"
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitContact([FromForm] ContactFormInputModel model)
    {
        // 1. Honeypot check
        if (!string.IsNullOrWhiteSpace(model.Website))
        {
            _logger.LogWarning("Spam honeypot triggered on contact form.");
            return Ok(new { success = true, message = "Thank you! Your message has been received." });
        }

        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(new { success = false, message = string.Join("; ", errors) });
        }

        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        var rateLimitKey = $"contact_ratelimit_{ip}";
        if (_cache.TryGetValue(rateLimitKey, out int messageCount) && messageCount >= 3)
        {
            return StatusCode(429, new { success = false, message = "Too many messages sent. Please wait an hour before submitting again." });
        }

        // Sanitize inputs
        var sanitizer = new HtmlSanitizer();
        var cleanName = sanitizer.Sanitize(model.Name);
        var cleanEmail = sanitizer.Sanitize(model.Email);
        var cleanSubject = sanitizer.Sanitize(model.Subject);
        var cleanMessage = sanitizer.Sanitize(model.Message);

        var msg = new ContactMessage
        {
            SenderName = cleanName,
            SenderEmail = cleanEmail,
            Subject = cleanSubject,
            Message = cleanMessage,
            SenderIpAddress = ip,
            SubmittedAtUtc = DateTime.UtcNow
        };

        await _db.ContactMessages.InsertOneAsync(msg);

        // Update rate limiter in cache
        _cache.Set(rateLimitKey, messageCount + 1, TimeSpan.FromHours(1));

        // Asynchronous email notification to Fady
        _ = _emailService.SendContactNotificationAsync(cleanName, cleanEmail, cleanSubject, cleanMessage);

        var feedback = "Thank you! Your message has been received. I will get back to you shortly.";

        return Ok(new { success = true, message = feedback });
    }

    public async Task<IActionResult> DownloadCv(bool inline = false)
    {
        var cvFilter = Builders<CvDocument>.Filter.And(
            Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true),
            Builders<CvDocument>.Filter.Or(
                Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "CV"),
                Builders<CvDocument>.Filter.Exists("documentType", false)
            )
        );
        var cv = await _db.CvDocuments
            .Find(cvFilter)
            .SortByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (cv == null)
        {
            var defaultCvPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "files", "Fady_Girgis_Youssef_CV.pdf");
            if (System.IO.File.Exists(defaultCvPath))
            {
                return inline
                    ? PhysicalFile(defaultCvPath, "application/pdf")
                    : PhysicalFile(defaultCvPath, "application/pdf", "Fady_Girgis_Youssef_CV.pdf");
            }
            return NotFound("CV document has not been uploaded yet.");
        }

        // Increment download counter
        var update = Builders<CvDocument>.Update.Inc(c => c.DownloadCount, 1);
        await _db.CvDocuments.UpdateOneAsync(c => c.Id == cv.Id, update);

        var physicalPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "cv", cv.FileName);
        if (!System.IO.File.Exists(physicalPath))
        {
            return NotFound("CV file not found on server.");
        }

        return inline
            ? PhysicalFile(physicalPath, "application/pdf")
            : PhysicalFile(physicalPath, "application/pdf", string.IsNullOrWhiteSpace(cv.OriginalFileName) ? "Fady_Girgis_Youssef_CV.pdf" : cv.OriginalFileName);
    }

    public async Task<IActionResult> DownloadResume(bool inline = false)
    {
        var resumeFilter = Builders<CvDocument>.Filter.And(
            Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true),
            Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "Resume")
        );
        var resume = await _db.CvDocuments
            .Find(resumeFilter)
            .SortByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        if (resume == null)
        {
            return NotFound("Resume document has not been uploaded yet.");
        }

        // Increment download counter
        var update = Builders<CvDocument>.Update.Inc(c => c.DownloadCount, 1);
        await _db.CvDocuments.UpdateOneAsync(c => c.Id == resume.Id, update);

        var physicalPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "resume", resume.FileName);
        if (!System.IO.File.Exists(physicalPath))
        {
            return NotFound("Resume file not found on server.");
        }

        return inline
            ? PhysicalFile(physicalPath, "application/pdf")
            : PhysicalFile(physicalPath, "application/pdf", string.IsNullOrWhiteSpace(resume.OriginalFileName) ? "Fady_Girgis_Youssef_Resume.pdf" : resume.OriginalFileName);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
