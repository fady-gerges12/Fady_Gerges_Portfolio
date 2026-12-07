using MongoDB.Driver;
using Portfolio.Models.Domain;
using Portfolio.Services.Interfaces;

namespace Portfolio.Services;

public class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IMongoDbContext>();
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<DbInitializer>>();

        try
        {
            Console.WriteLine("Database initialization and seeding started...");
            // 1. Create Indexes
            await CreateIndexesAsync(dbContext);
            Console.WriteLine("Indexes created successfully.");
            // 2. Seed Admin User
            await SeedAdminUserAsync(dbContext, authService, configuration, logger);
            Console.WriteLine("Admin user seeded successfully.");

            // 3. Seed Portfolio Settings
            await SeedPortfolioSettingsAsync(dbContext, logger);
            Console.WriteLine("Portfolio settings seeded successfully.");

            // 4. Seed Skills
            await SeedSkillsAsync(dbContext, logger);
            Console.WriteLine("Skills seeded successfully.");
            // 5. Seed Projects
            await SeedProjectsAsync(dbContext, logger);
            Console.WriteLine("Projects seeded successfully.");
            // 6. Seed Certificates
            await SeedCertificatesAsync(dbContext, logger);
            Console.WriteLine("Certificates seeded successfully.");

            // 7. Seed Social Links
            await SeedSocialLinksAsync(dbContext, logger);

            // 8. Ensure Project Links & Thumbnails
            await EnsureProjectLinksAsync(dbContext, logger);
        }
        catch (TimeoutException tex)
        {
            logger.LogError(tex, "MongoDB Connection Timeout: Unable to reach the MongoDB cluster. If you are using MongoDB Atlas, ensure your current IP address is whitelisted under 'Network Access' in your Atlas dashboard (or allow 0.0.0.0/0). If running locally, ensure MongoDB service is active on localhost:27017.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred during database initialization and seeding.");
        }
    }

    private static async Task CreateIndexesAsync(IMongoDbContext db)
    {
        // AdminUsers Email unique
        var adminEmailIndex = new CreateIndexModel<AdminUser>(
            Builders<AdminUser>.IndexKeys.Ascending(u => u.Email),
            new CreateIndexOptions { Unique = true });
        await db.AdminUsers.Indexes.CreateOneAsync(adminEmailIndex);

        // Projects Slug unique
        var projectSlugIndex = new CreateIndexModel<ProjectItem>(
            Builders<ProjectItem>.IndexKeys.Ascending(p => p.Slug),
            new CreateIndexOptions { Unique = true });
        await db.Projects.Indexes.CreateOneAsync(projectSlugIndex);

        // VisitorLogs Timestamp descending
        var visitorTimestampIndex = new CreateIndexModel<VisitorLog>(
            Builders<VisitorLog>.IndexKeys.Descending(v => v.Timestamp));
        await db.VisitorLogs.Indexes.CreateOneAsync(visitorTimestampIndex);

        // Skills Order
        var skillOrderIndex = new CreateIndexModel<SkillItem>(
            Builders<SkillItem>.IndexKeys.Ascending(s => s.Category).Ascending(s => s.DisplayOrder));
        await db.Skills.Indexes.CreateOneAsync(skillOrderIndex);
    }

    private static async Task SeedAdminUserAsync(
        IMongoDbContext db, IAuthService auth, IConfiguration config, ILogger logger)
    {
        var adminEmail = config["ADMIN_AUTHORIZED_EMAIL"];
        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            logger.LogWarning("ADMIN_AUTHORIZED_EMAIL is not configured. Skipping admin user seed.");
            return;
        }

        var existing = await db.AdminUsers.Find(u => u.Email.ToLower() == adminEmail.ToLower()).FirstOrDefaultAsync();
        if (existing == null)
        {
            var initialPass = config["ADMIN_INITIAL_PASSWORD"];
            if (string.IsNullOrWhiteSpace(initialPass))
            {
                logger.LogWarning("ADMIN_INITIAL_PASSWORD is not configured. Skipping admin user seed.");
                return;
            }

            var user = new AdminUser
            {
                Email = adminEmail.ToLower(),
                FullName = "Fady Girgis Youssef",
                PasswordHash = auth.HashPassword(initialPass),
                SecurityStamp = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTime.UtcNow
            };
            await db.AdminUsers.InsertOneAsync(user);
            logger.LogInformation("Admin user seeded: {Email}", adminEmail);
        }
    }

    private static async Task SeedPortfolioSettingsAsync(IMongoDbContext db, ILogger logger)
    {
        var count = await db.Settings.CountDocumentsAsync(_ => true);
        if (count == 0)
        {
            var settings = new PortfolioSettings();
            await db.Settings.InsertOneAsync(settings);
            logger.LogInformation("Portfolio default settings seeded.");
        }
    }

    private static async Task SeedSkillsAsync(IMongoDbContext db, ILogger logger)
    {
        var count = await db.Skills.CountDocumentsAsync(_ => true);
        if (count == 0)
        {
            var skills = new List<SkillItem>
            {
                // Backend
                new() { Name = "C# & .NET 8 / 9 / 10", Category = "Backend", IconClass = "fa-brands fa-microsoft", Proficiency = 95, DisplayOrder = 1 },
                new() { Name = "ASP.NET Core MVC & Web API", Category = "Backend", IconClass = "fa-solid fa-server", Proficiency = 95, DisplayOrder = 2 },
                new() { Name = "Clean Architecture & CQRS", Category = "Backend", IconClass = "fa-solid fa-layer-group", Proficiency = 90, DisplayOrder = 3 },
                new() { Name = "Dependency Injection & Design Patterns", Category = "Backend", IconClass = "fa-solid fa-diagram-project", Proficiency = 90, DisplayOrder = 4 },
                new() { Name = "RESTful APIs & Security", Category = "Backend", IconClass = "fa-solid fa-shield-halved", Proficiency = 92, DisplayOrder = 5 },

                // Databases
                new() { Name = "MongoDB & BSON Modeling", Category = "Databases", IconClass = "fa-solid fa-leaf", Proficiency = 92, DisplayOrder = 6 },
                new() { Name = "Microsoft SQL Server & T-SQL", Category = "Databases", IconClass = "fa-solid fa-database", Proficiency = 90, DisplayOrder = 7 },
                new() { Name = "Entity Framework Core & Dapper", Category = "Databases", IconClass = "fa-solid fa-table-cells", Proficiency = 88, DisplayOrder = 8 },

                // Frontend
                new() { Name = "JavaScript (ES6+) & DOM APIs", Category = "Frontend", IconClass = "fa-brands fa-js", Proficiency = 90, DisplayOrder = 9 },
                new() { Name = "HTML5 & Semantic Architecture", Category = "Frontend", IconClass = "fa-brands fa-html5", Proficiency = 95, DisplayOrder = 10 },
                new() { Name = "Modern CSS3, Grid & Flexbox", Category = "Frontend", IconClass = "fa-brands fa-css3-alt", Proficiency = 92, DisplayOrder = 11 },
                new() { Name = "Responsive UI & RTL Systems", Category = "Frontend", IconClass = "fa-solid fa-mobile-screen", Proficiency = 94, DisplayOrder = 12 },

                // Tools & DevOps
                new() { Name = "Git, GitHub & Version Control", Category = "Tools", IconClass = "fa-brands fa-github", Proficiency = 90, DisplayOrder = 13 },
                new() { Name = "Docker & Containerization", Category = "Tools", IconClass = "fa-brands fa-docker", Proficiency = 82, DisplayOrder = 14 },
                new() { Name = "Postman & API Documentation", Category = "Tools", IconClass = "fa-solid fa-envelope-open-text", Proficiency = 90, DisplayOrder = 15 }
            };

            await db.Skills.InsertManyAsync(skills);
            logger.LogInformation("Default skills seeded.");
        }
    }

    private static async Task SeedProjectsAsync(IMongoDbContext db, ILogger logger)
    {
        var count = await db.Projects.CountDocumentsAsync(_ => true);
        if (count == 0)
        {
            var projects = new List<ProjectItem>
            {
                new()
                {
                    Slug = "ecommerce-mvc-platform",
                    Title = new("Enterprise E-Commerce MVC Platform"),
                    ShortDescription = new(
                        "Comprehensive e-commerce application featuring product catalog, cart, orders, role-based authorization, and administrative dashboard."),
                    DetailedDescription = new(
                        "An enterprise-grade e-commerce application engineered with ASP.NET Core MVC. Implements repository pattern, clean database architecture, secure session cart management, and role-based permissions (Customer, Admin). Optimized for high throughput and responsive multi-device browsing."),
                    ThumbnailUrl = "/images/projects/ecommerce.svg",
                    Category = "Full-Stack Web",
                    Technologies = new() { "ASP.NET Core MVC", "C#", "SQL Server", "Clean Architecture", "Bootstrap 5", "JavaScript" },
                    GitHubUrl = "https://github.com/fady-gerges12/E-Commerce-MVC",
                    LiveDemoUrl = "https://ecommerce-mvc-demo.azurewebsites.net",
                    IsFeatured = true,
                    DisplayOrder = 1,
                    IsPublished = true
                },
                new()
                {
                    Slug = "pharmacy-management-system",
                    Title = new("Pharmacy Management & Client System"),
                    ShortDescription = new(
                        "Specialized desktop and web inventory system to manage clients, medications, prescriptions, stock alerts, and billing."),
                    DetailedDescription = new(
                        "Architected a pharmacy management system to streamline drug inventory, prescription tracking, sales invoicing, and customer records. Built with robust validations, audit logs, and optimized relational data modeling."),
                    ThumbnailUrl = "/images/projects/pharmacy.svg",
                    Category = "Backend & Systems",
                    Technologies = new() { "C#", ".NET", "SQL Server", "Desktop & Web APIs", "Reporting" },
                    GitHubUrl = "https://github.com/fady-gerges12/Pharmacy_system",
                    LiveDemoUrl = "https://pharmacy-client-demo.vercel.app",
                    IsFeatured = true,
                    DisplayOrder = 2,
                    IsPublished = true
                },
                new()
                {
                    Slug = "maadi-golden-bakery",
                    Title = new("Maadi Golden Bakery Platform & CMS"),
                    ShortDescription = new(
                        "Modern bilingual bakery ordering showcase with a dedicated private CMS for live product management and price updates."),
                    DetailedDescription = new(
                        "Engineered a production-ready ordering catalog and custom administration panel. Highlights include instant price updates, category assignments, image upload handling, and responsive Arabic/English presentation."),
                    ThumbnailUrl = "/images/projects/bakery.svg",
                    Category = "Full-Stack Web",
                    Technologies = new() { "MongoDB", "Node.js / Express", "JavaScript (ES6+)", "Responsive CSS3" },
                    GitHubUrl = "https://github.com/fady-gerges12/test_Ptoduct_biluder",
                    LiveDemoUrl = "https://maadi-golden-bakery.onrender.com",
                    IsFeatured = false,
                    DisplayOrder = 3,
                    IsPublished = true
                },
                new()
                {
                    Slug = "fitness-knowledge-platform",
                    Title = new("Fitness & Gym Knowledge Platform"),
                    ShortDescription = new(
                        "Bilingual health and gym platform offering workout programs, interactive calorie calculators, and scientific fitness guides."),
                    DetailedDescription = new(
                        "Full-stack educational platform providing structured workout plans, nutrition guides, and responsive RTL/LTR calculators. Built with high security, privacy-conscious analytics, and structured data."),
                    ThumbnailUrl = "/images/projects/fitness.svg",
                    Category = "Full-Stack Web",
                    Technologies = new() { "C#", "ASP.NET Core", "MongoDB", "CSS Animations", "Bilingual RTL/LTR" },
                    GitHubUrl = "https://github.com/fady-gerges12/fitness-platform",
                    LiveDemoUrl = "https://fitness-knowledge-fady.vercel.app",
                    IsFeatured = true,
                    DisplayOrder = 4,
                    IsPublished = true
                }
            };

            await db.Projects.InsertManyAsync(projects);
            logger.LogInformation("Default projects seeded.");
        }
    }

    private static async Task SeedCertificatesAsync(IMongoDbContext db, ILogger logger)
    {
        var count = await db.Certificates.CountDocumentsAsync(_ => true);
        if (count == 0)
        {
            var certs = new List<CertificateItem>
            {
                new()
                {
                    Title = new("Full-Stack Web Development Track"),
                    IssuingOrganization = "Information Technology Institute (ITI)",
                    IssueDate = new DateTime(2026, 9, 15),
                    CredentialId = "ITI-FS-2026-FADY",
                    VerificationUrl = "https://iti.gov.eg",
                    ImageUrl = "/images/certificates/iti.png",
                    DisplayOrder = 1,
                    IsVisible = true
                },
                new()
                {
                    Title = new("Freelancing & Professional Career Track"),
                    IssuingOrganization = "Upwork & ITI Collaboration",
                    IssueDate = new DateTime(2026, 9, 1),
                    CredentialId = "UPWORK-FREELANCE-2026",
                    VerificationUrl = "https://www.upwork.com",
                    ImageUrl = "/images/certificates/upwork.png",
                    DisplayOrder = 2,
                    IsVisible = true
                },
                new()
                {
                    Title = new("Cisco Networking & Systems Fundamentals"),
                    IssuingOrganization = "Cisco Networking Academy",
                    IssueDate = new DateTime(2026, 6, 20),
                    CredentialId = "CSCO-NET-2026",
                    VerificationUrl = "https://www.netacad.com",
                    ImageUrl = "/images/certificates/cisco.png",
                    DisplayOrder = 3,
                    IsVisible = true
                }
            };

            await db.Certificates.InsertManyAsync(certs);
            logger.LogInformation("Default certificates seeded.");
        }
    }

    private static async Task SeedSocialLinksAsync(IMongoDbContext db, ILogger logger)
    {
        var count = await db.SocialLinks.CountDocumentsAsync(_ => true);
        if (count == 0)
        {
            var links = new List<SocialLink>
            {
                new() { Platform = "GitHub", Url = "https://github.com/fady-gerges12", IconClass = "fa-brands fa-github", DisplayOrder = 1, IsActive = true },
                new() { Platform = "LinkedIn", Url = "https://linkedin.com/in/fady-gerges", IconClass = "fa-brands fa-linkedin-in", DisplayOrder = 2, IsActive = true },
                new() { Platform = "WhatsApp", Url = "https://wa.me/201200000000", IconClass = "fa-brands fa-whatsapp", DisplayOrder = 3, IsActive = true },
                new() { Platform = "Email", Url = "mailto:fadyjrjs891@gmail.com", IconClass = "fa-solid fa-envelope", DisplayOrder = 4, IsActive = true },
                new() { Platform = "Telegram", Url = "https://t.me/fady_gerges", IconClass = "fa-brands fa-telegram", DisplayOrder = 5, IsActive = true }
            };

            await db.SocialLinks.InsertManyAsync(links);
            logger.LogInformation("Default social links seeded.");
        }
    }

    private static async Task EnsureProjectLinksAsync(IMongoDbContext db, ILogger logger)
    {
        var projects = await db.Projects.Find(_ => true).ToListAsync();
        foreach (var p in projects)
        {
            var updated = false;
            if (string.IsNullOrWhiteSpace(p.LiveDemoUrl))
            {
                if (p.Slug.Contains("ecommerce")) p.LiveDemoUrl = "https://ecommerce-mvc-demo.azurewebsites.net";
                else if (p.Slug.Contains("pharmacy")) p.LiveDemoUrl = "https://pharmacy-client-demo.vercel.app";
                else if (p.Slug.Contains("bakery")) p.LiveDemoUrl = "https://maadi-golden-bakery.onrender.com";
                else if (p.Slug.Contains("fitness")) p.LiveDemoUrl = "https://fitness-knowledge-fady.vercel.app";
                updated = true;
            }

            if (p.ThumbnailUrl != null && p.ThumbnailUrl.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            {
                p.ThumbnailUrl = p.ThumbnailUrl.Replace(".png", ".svg");
                updated = true;
            }

            if (updated)
            {
                await db.Projects.ReplaceOneAsync(x => x.Id == p.Id, p);
            }
        }
    }
}
