using Ganss.Xss;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using Portfolio.Models.Domain;
using Portfolio.Models.ViewModels.Admin;
using Portfolio.Services.Interfaces;

namespace Portfolio.Controllers;

[Authorize(Roles = "Administrator")]
public class AdminController : Controller
{
    private readonly IMongoDbContext _db;
    private readonly IVisitorTrackingService _visitorService;
    private readonly IFileStorageService _fileService;
    private readonly IConfiguration _config;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        IMongoDbContext db,
        IVisitorTrackingService visitorService,
        IFileStorageService fileService,
        IConfiguration config,
        ILogger<AdminController> logger)
    {
        _db = db;
        _visitorService = visitorService;
        _fileService = fileService;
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

    // ==========================================
    // 1. DASHBOARD ANALYTICS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var (totalVisits, uniqueVisitors, recentVisitors) = await _visitorService.GetAnalyticsAsync(20);

        var totalProjects = await _db.Projects.CountDocumentsAsync(_ => true);
        var publishedProjects = await _db.Projects.CountDocumentsAsync(p => p.IsPublished);
        var totalSkills = await _db.Skills.CountDocumentsAsync(_ => true);
        var totalCerts = await _db.Certificates.CountDocumentsAsync(_ => true);
        var unreadMessages = await _db.ContactMessages.CountDocumentsAsync(m => !m.IsRead && !m.IsArchived);
        
        var cvFilter = Builders<CvDocument>.Filter.And(
            Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true),
            Builders<CvDocument>.Filter.Or(
                Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "CV"),
                Builders<CvDocument>.Filter.Exists("documentType", false)
            )
        );
        var cvDoc = await _db.CvDocuments.Find(cvFilter).FirstOrDefaultAsync();
        var cvDownloads = cvDoc?.DownloadCount ?? 0;

        var recentSecurity = await _db.SecurityLogs
            .Find(_ => true)
            .SortByDescending(s => s.Timestamp)
            .Limit(10)
            .ToListAsync();

        var recentMessages = await _db.ContactMessages
            .Find(m => !m.IsArchived)
            .SortByDescending(m => m.SubmittedAtUtc)
            .Limit(5)
            .ToListAsync();

        var vm = new DashboardAnalyticsViewModel
        {
            TotalVisits = totalVisits,
            UniqueVisitors = uniqueVisitors,
            TotalProjects = totalProjects,
            PublishedProjects = publishedProjects,
            TotalSkills = totalSkills,
            TotalCertificates = totalCerts,
            UnreadMessages = unreadMessages,
            CvDownloads = cvDownloads,
            RecentVisitors = recentVisitors,
            RecentSecurityLogs = recentSecurity,
            RecentMessages = recentMessages
        };

        ViewBag.AdminSecret = AdminSecret;
        return View(vm);
    }

    // ==========================================
    // 2. HERO & ABOUT CMS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> HeroAbout()
    {
        var settings = await _db.Settings.Find(_ => true).FirstOrDefaultAsync() ?? new PortfolioSettings();

        var vm = new HeroAboutEditViewModel
        {
            FullNameEn = settings.FullName,
            TitleEn = settings.Title,
            HeadlineEn = settings.Headline,
            ShortBioEn = settings.ShortBio,
            AboutMeEn = settings.AboutMe,
            AcademicBackgroundEn = settings.AcademicBackground,
            ExistingAvatarUrl = settings.AvatarUrl,
            YearsOfExperience = settings.YearsOfExperience,
            CompletedProjectsCount = settings.CompletedProjectsCount,
            PrimaryEmail = settings.PrimaryEmail,
            PhoneNumber = settings.PhoneNumber,
            WhatsAppNumber = settings.WhatsAppNumber,
            LocationEn = settings.Location,
            IsAvailableForHire = settings.IsAvailableForHire
        };

        ViewBag.AdminSecret = AdminSecret;
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HeroAbout(HeroAboutEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AdminSecret = AdminSecret;
            return View(model);
        }
        var settings = await _db.Settings.Find(_ => true).FirstOrDefaultAsync() ?? new PortfolioSettings();
        // Handle avatar upload if provided
        if (model.AvatarFile != null)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var (success, error, relativeUrl) = await _fileService.SaveFileAsync(model.AvatarFile, "avatars", allowed);
            if (success && relativeUrl != null)
            {
                settings.AvatarUrl = relativeUrl;
            }
            else
            {
                ModelState.AddModelError(string.Empty, error);
                ViewBag.AdminSecret = AdminSecret;
                return View(model);
            }
        }
        settings.FullName = model.FullNameEn;
        settings.Title = model.TitleEn;
        settings.Headline = model.HeadlineEn;
        settings.ShortBio = model.ShortBioEn;
        settings.AboutMe = model.AboutMeEn;
        settings.AcademicBackground = model.AcademicBackgroundEn ?? string.Empty;
        settings.YearsOfExperience = model.YearsOfExperience;
        settings.CompletedProjectsCount = model.CompletedProjectsCount;
        settings.PrimaryEmail = model.PrimaryEmail;
        settings.PhoneNumber = model.PhoneNumber ?? string.Empty;
        settings.WhatsAppNumber = model.WhatsAppNumber ?? string.Empty;
        settings.Location = model.LocationEn ?? string.Empty;
        settings.IsAvailableForHire = model.IsAvailableForHire;
        settings.UpdatedAt = DateTime.UtcNow;
        if (settings.Id == ObjectId.Empty)
        {
            await _db.Settings.InsertOneAsync(settings);
        }
        else
        {
            await _db.Settings.ReplaceOneAsync(s => s.Id == settings.Id, settings);
        }
        TempData["SuccessMessage"] = "Profile and About Me content updated successfully.";
        return Redirect($"/{AdminSecret}/heroabout");
    }

    // ==========================================
    // 3. SKILLS CMS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Skills()
    {
        var skills = await _db.Skills
            .Find(_ => true)
            .SortBy(s => s.Category)
            .ThenBy(s => s.DisplayOrder)
            .ToListAsync();

        ViewBag.AdminSecret = AdminSecret;
        return View(skills);
    }

    [HttpGet]
    public async Task<IActionResult> CreateOrEditSkill(string? id)
    {
        ViewBag.AdminSecret = AdminSecret;
        if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out var objId))
        {
            return View(new SkillEditViewModel());
        }

        var skill = await _db.Skills.Find(s => s.Id == objId).FirstOrDefaultAsync();
        if (skill == null) return NotFound();

        var vm = new SkillEditViewModel
        {
            Id = skill.Id.ToString(),
            Name = skill.Name,
            Category = skill.Category,
            IconClass = skill.IconClass,
            DisplayOrder = skill.DisplayOrder,
            IsVisible = skill.IsVisible
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrEditSkill(SkillEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AdminSecret = AdminSecret;
            return View(model);
        }

        if (string.IsNullOrWhiteSpace(model.Id) || !ObjectId.TryParse(model.Id, out var objId))
        {
            var skill = new SkillItem
            {
                Name = model.Name,
                Category = model.Category,
                IconClass = model.IconClass,
                Proficiency = 90,
                DisplayOrder = model.DisplayOrder,
                IsVisible = model.IsVisible,
                CreatedAt = DateTime.UtcNow
            };
            await _db.Skills.InsertOneAsync(skill);
            TempData["SuccessMessage"] = "Skill created successfully.";
        }
        else
        {
            var skill = await _db.Skills.Find(s => s.Id == objId).FirstOrDefaultAsync();
            if (skill == null) return NotFound();

            skill.Name = model.Name;
            skill.Category = model.Category;
            skill.IconClass = model.IconClass;
            skill.DisplayOrder = model.DisplayOrder;
            skill.IsVisible = model.IsVisible;
            skill.UpdatedAt = DateTime.UtcNow;

            await _db.Skills.ReplaceOneAsync(s => s.Id == objId, skill);
            TempData["SuccessMessage"] = "Skill updated successfully.";
        }

        return Redirect($"/{AdminSecret}/skills");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSkill(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            await _db.Skills.DeleteOneAsync(s => s.Id == objId);
            TempData["SuccessMessage"] = "Skill deleted.";
        }
        return Redirect($"/{AdminSecret}/skills");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleSkillVisibility(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            var skill = await _db.Skills.Find(s => s.Id == objId).FirstOrDefaultAsync();
            if (skill != null)
            {
                skill.IsVisible = !skill.IsVisible;
                skill.UpdatedAt = DateTime.UtcNow;
                await _db.Skills.ReplaceOneAsync(s => s.Id == objId, skill);
            }
        }
        return Redirect($"/{AdminSecret}/skills");
    }

    // ==========================================
    // 4. PROJECTS CMS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Projects()
    {
        var projects = await _db.Projects
            .Find(_ => true)
            .SortBy(p => p.DisplayOrder)
            .ToListAsync();

        ViewBag.AdminSecret = AdminSecret;
        return View(projects);
    }

    [HttpGet]
    public async Task<IActionResult> CreateOrEditProject(string? id)
    {
        ViewBag.AdminSecret = AdminSecret;
        if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out var objId))
        {
            return View(new ProjectEditViewModel());
        }

        var project = await _db.Projects.Find(p => p.Id == objId).FirstOrDefaultAsync();
        if (project == null) return NotFound();

        var vm = new ProjectEditViewModel
        {
            Id = project.Id.ToString(),
            TitleEn = project.Title,
            ShortDescriptionEn = project.ShortDescription,
            ExistingThumbnailUrl = project.ThumbnailUrl,
            TechnologiesCommaSeparated = string.Join(", ", project.Technologies),
            Category = project.Category,
            GitHubUrl = project.GitHubUrl,
            LiveDemoUrl = project.LiveDemoUrl,
            IsFeatured = project.IsFeatured,
            DisplayOrder = project.DisplayOrder,
            IsPublished = project.IsPublished
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrEditProject(ProjectEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AdminSecret = AdminSecret;
            return View(model);
        }

        var allowedImages = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        ObjectId objId = ObjectId.Empty;
        var isNew = string.IsNullOrWhiteSpace(model.Id) || !ObjectId.TryParse(model.Id, out objId);

        ProjectItem project;
        if (isNew)
        {
            project = new ProjectItem { CreatedAt = DateTime.UtcNow };
        }
        else
        {
            project = await _db.Projects.Find(p => p.Id == objId).FirstOrDefaultAsync() ?? new ProjectItem();
        }

        // Upload Thumbnail if provided
        if (model.ThumbnailFile != null)
        {
            var (success, error, relUrl) = await _fileService.SaveFileAsync(model.ThumbnailFile, "projects", allowedImages);
            if (success && relUrl != null)
            {
                project.ThumbnailUrl = relUrl;
            }
            else
            {
                ModelState.AddModelError(string.Empty, error);
                ViewBag.AdminSecret = AdminSecret;
                return View(model);
            }
        }
        else if (isNew)
        {
            project.ThumbnailUrl = "/images/projects/default.svg";
        }

        // Parse technologies
        var techs = (model.TechnologiesCommaSeparated ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        if (isNew || string.IsNullOrWhiteSpace(project.Slug))
        {
            var baseSlug = System.Text.RegularExpressions.Regex.Replace(
                (model.TitleEn ?? "project").Trim().ToLowerInvariant(), @"[^a-z0-9]+", "-").Trim('-');
            if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "project";
            var existingSlug = await _db.Projects.Find(p => p.Slug == baseSlug).AnyAsync();
            project.Slug = existingSlug ? $"{baseSlug}-{Guid.NewGuid().ToString("N")[..6]}" : baseSlug;
        }

        project.Title = model.TitleEn;
        project.ShortDescription = model.ShortDescriptionEn;
        project.Technologies = techs;
        project.Category = model.Category;
        project.GitHubUrl = model.GitHubUrl;
        project.LiveDemoUrl = model.LiveDemoUrl;
        project.IsFeatured = model.IsFeatured;
        project.DisplayOrder = model.DisplayOrder;
        project.IsPublished = model.IsPublished;
        project.UpdatedAt = DateTime.UtcNow;

        if (isNew)
        {
            await _db.Projects.InsertOneAsync(project);
            TempData["SuccessMessage"] = "Project created successfully.";
        }
        else
        {
            await _db.Projects.ReplaceOneAsync(p => p.Id == project.Id, project);
            TempData["SuccessMessage"] = "Project updated successfully.";
        }

        return Redirect($"/{AdminSecret}/projects");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProject(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            await _db.Projects.DeleteOneAsync(p => p.Id == objId);
            TempData["SuccessMessage"] = "Project deleted.";
        }
        return Redirect($"/{AdminSecret}/projects");
    }

    // ==========================================
    // 5. CERTIFICATES CMS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Certificates()
    {
        var certs = await _db.Certificates
            .Find(_ => true)
            .SortBy(c => c.DisplayOrder)
            .ToListAsync();

        ViewBag.AdminSecret = AdminSecret;
        return View(certs);
    }

    [HttpGet]
    public async Task<IActionResult> CreateOrEditCertificate(string? id)
    {
        ViewBag.AdminSecret = AdminSecret;
        if (string.IsNullOrWhiteSpace(id) || !ObjectId.TryParse(id, out var objId))
        {
            return View(new CertificateEditViewModel());
        }

        var cert = await _db.Certificates.Find(c => c.Id == objId).FirstOrDefaultAsync();
        if (cert == null) return NotFound();

        var vm = new CertificateEditViewModel
        {
            Id = cert.Id.ToString(),
            TitleEn = cert.Title,
            IssuingOrganization = cert.IssuingOrganization,
            IssueDate = cert.IssueDate,
            CredentialId = cert.CredentialId,
            VerificationUrl = cert.VerificationUrl,
            ExistingImageUrl = cert.ImageUrl,
            DisplayOrder = cert.DisplayOrder,
            IsVisible = cert.IsVisible
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrEditCertificate(CertificateEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.AdminSecret = AdminSecret;
            return View(model);
        }

        ObjectId certObjId = ObjectId.Empty;
        var isNew = string.IsNullOrWhiteSpace(model.Id) || !ObjectId.TryParse(model.Id, out certObjId);
        CertificateItem cert;
        if (isNew)
        {
            cert = new CertificateItem { CreatedAt = DateTime.UtcNow };
        }
        else
        {
            cert = await _db.Certificates.Find(c => c.Id == certObjId).FirstOrDefaultAsync() ?? new CertificateItem();
        }

        if (model.ImageFile != null)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".pdf" };
            var (success, error, relUrl) = await _fileService.SaveFileAsync(model.ImageFile, "certificates", allowed);
            if (success && relUrl != null)
            {
                cert.ImageUrl = relUrl;
            }
            else
            {
                ModelState.AddModelError(string.Empty, error);
                ViewBag.AdminSecret = AdminSecret;
                return View(model);
            }
        }

        cert.Title = model.TitleEn;
        cert.IssuingOrganization = model.IssuingOrganization;
        cert.IssueDate = model.IssueDate;
        cert.CredentialId = model.CredentialId;
        cert.VerificationUrl = model.VerificationUrl;
        cert.DisplayOrder = model.DisplayOrder;
        cert.IsVisible = model.IsVisible;
        cert.UpdatedAt = DateTime.UtcNow;

        if (isNew)
        {
            await _db.Certificates.InsertOneAsync(cert);
            TempData["SuccessMessage"] = "Certificate created successfully.";
        }
        else
        {
            await _db.Certificates.ReplaceOneAsync(c => c.Id == cert.Id, cert);
            TempData["SuccessMessage"] = "Certificate updated successfully.";
        }

        return Redirect($"/{AdminSecret}/certificates");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCertificate(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            await _db.Certificates.DeleteOneAsync(c => c.Id == objId);
            TempData["SuccessMessage"] = "Certificate deleted.";
        }
        return Redirect($"/{AdminSecret}/certificates");
    }

    // ==========================================
    // 6. SOCIAL LINKS CMS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> SocialLinks()
    {
        var links = await _db.SocialLinks
            .Find(_ => true)
            .SortBy(s => s.DisplayOrder)
            .ToListAsync();

        ViewBag.AdminSecret = AdminSecret;
        return View(links);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateOrEditSocialLink(SocialLinkEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Invalid social link data.";
            return Redirect($"/{AdminSecret}/sociallinks");
        }

        if (string.IsNullOrWhiteSpace(model.Id) || !ObjectId.TryParse(model.Id, out var objId))
        {
            var link = new SocialLink
            {
                Platform = model.Platform,
                Url = model.Url,
                IconClass = model.IconClass,
                DisplayOrder = model.DisplayOrder,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };
            await _db.SocialLinks.InsertOneAsync(link);
            TempData["SuccessMessage"] = "Social link added.";
        }
        else
        {
            var link = await _db.SocialLinks.Find(s => s.Id == objId).FirstOrDefaultAsync();
            if (link != null)
            {
                link.Platform = model.Platform;
                link.Url = model.Url;
                link.IconClass = model.IconClass;
                link.DisplayOrder = model.DisplayOrder;
                link.IsActive = model.IsActive;
                link.UpdatedAt = DateTime.UtcNow;
                await _db.SocialLinks.ReplaceOneAsync(s => s.Id == objId, link);
                TempData["SuccessMessage"] = "Social link updated.";
            }
        }

        return Redirect($"/{AdminSecret}/sociallinks");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSocialLink(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            await _db.SocialLinks.DeleteOneAsync(s => s.Id == objId);
            TempData["SuccessMessage"] = "Social link removed.";
        }
        return Redirect($"/{AdminSecret}/sociallinks");
    }

    // ==========================================
    // 7. INBOX & MESSAGES
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Messages()
    {
        var messages = await _db.ContactMessages
            .Find(m => !m.IsArchived)
            .SortByDescending(m => m.SubmittedAtUtc)
            .ToListAsync();

        ViewBag.AdminSecret = AdminSecret;
        return View(messages);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleMessageRead(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            var msg = await _db.ContactMessages.Find(m => m.Id == objId).FirstOrDefaultAsync();
            if (msg != null)
            {
                msg.IsRead = !msg.IsRead;
                await _db.ContactMessages.ReplaceOneAsync(m => m.Id == objId, msg);
            }
        }
        return Redirect($"/{AdminSecret}/messages");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ArchiveMessage(string id)
    {
        if (ObjectId.TryParse(id, out var objId))
        {
            var update = Builders<ContactMessage>.Update.Set(m => m.IsArchived, true);
            await _db.ContactMessages.UpdateOneAsync(m => m.Id == objId, update);
            TempData["SuccessMessage"] = "Message archived.";
        }
        return Redirect($"/{AdminSecret}/messages");
    }

    // ==========================================
    // 8. CV / RESUME MANAGER
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> CvManager()
    {
        var cvFilter = Builders<CvDocument>.Filter.Or(
            Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "CV"),
            Builders<CvDocument>.Filter.Exists("documentType", false)
        );
        var resumeFilter = Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "Resume");

        var currentCv = await _db.CvDocuments
            .Find(Builders<CvDocument>.Filter.And(cvFilter, Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true)))
            .SortByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        var cvHistory = await _db.CvDocuments
            .Find(cvFilter)
            .SortByDescending(c => c.CreatedAt)
            .ToListAsync();

        var currentResume = await _db.CvDocuments
            .Find(Builders<CvDocument>.Filter.And(resumeFilter, Builders<CvDocument>.Filter.Eq(c => c.IsCurrent, true)))
            .SortByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync();

        var resumeHistory = await _db.CvDocuments
            .Find(resumeFilter)
            .SortByDescending(c => c.CreatedAt)
            .ToListAsync();

        ViewBag.CurrentCv = currentCv;
        ViewBag.CurrentResume = currentResume;
        ViewBag.ResumeHistory = resumeHistory;
        ViewBag.AdminSecret = AdminSecret;
        return View(cvHistory);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadCv(IFormFile cvFile)
    {
        if (cvFile == null || cvFile.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a valid CV PDF file.";
            return Redirect($"/{AdminSecret}/cvmanager");
        }

        var allowed = new[] { ".pdf" };
        var (success, error, relUrl) = await _fileService.SaveFileAsync(cvFile, "cv", allowed, 10485760); // 10MB
        if (!success || relUrl == null)
        {
            TempData["ErrorMessage"] = error;
            return Redirect($"/{AdminSecret}/cvmanager");
        }

        // Mark only existing CV documents as not current
        var cvFilter = Builders<CvDocument>.Filter.Or(
            Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "CV"),
            Builders<CvDocument>.Filter.Exists("documentType", false)
        );
        var updatePrevious = Builders<CvDocument>.Update.Set(c => c.IsCurrent, false);
        await _db.CvDocuments.UpdateManyAsync(cvFilter, updatePrevious);

        var doc = new CvDocument
        {
            DocumentType = "CV",
            FileName = Path.GetFileName(relUrl),
            OriginalFileName = cvFile.FileName,
            FileSizeBytes = cvFile.Length,
            IsCurrent = true,
            DownloadCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        await _db.CvDocuments.InsertOneAsync(doc);
        TempData["SuccessMessage"] = "New CV uploaded and set as current.";
        return Redirect($"/{AdminSecret}/cvmanager");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadResume(IFormFile resumeFile)
    {
        if (resumeFile == null || resumeFile.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a valid Resume PDF file.";
            return Redirect($"/{AdminSecret}/cvmanager");
        }

        var allowed = new[] { ".pdf" };
        var (success, error, relUrl) = await _fileService.SaveFileAsync(resumeFile, "resume", allowed, 10485760); // 10MB
        if (!success || relUrl == null)
        {
            TempData["ErrorMessage"] = error;
            return Redirect($"/{AdminSecret}/cvmanager");
        }

        // Mark only existing Resume documents as not current
        var resumeFilter = Builders<CvDocument>.Filter.Eq(c => c.DocumentType, "Resume");
        var updatePrevious = Builders<CvDocument>.Update.Set(c => c.IsCurrent, false);
        await _db.CvDocuments.UpdateManyAsync(resumeFilter, updatePrevious);

        var doc = new CvDocument
        {
            DocumentType = "Resume",
            FileName = Path.GetFileName(relUrl),
            OriginalFileName = resumeFile.FileName,
            FileSizeBytes = resumeFile.Length,
            IsCurrent = true,
            DownloadCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        await _db.CvDocuments.InsertOneAsync(doc);
        TempData["SuccessMessage"] = "New Resume uploaded and set as current.";
        return Redirect($"/{AdminSecret}/cvmanager");
    }

    // ==========================================
    // 9. SETTINGS & SECURITY LOGS
    // ==========================================
    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        var logs = await _db.SecurityLogs
            .Find(_ => true)
            .SortByDescending(s => s.Timestamp)
            .Limit(30)
            .ToListAsync();

        ViewBag.AdminSecret = AdminSecret;
        return View(logs);
    }
}
