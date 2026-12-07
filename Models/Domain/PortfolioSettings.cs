using MongoDB.Bson.Serialization.Attributes;

namespace Portfolio.Models.Domain;

public class PortfolioSettings : BaseEntity
{
    [BsonElement("fullName")]
    public string FullName { get; set; } = new("Fady Girgis Youssef");

    [BsonElement("title")]
    public string Title { get; set; } = new("Full-Stack Developer");

    [BsonElement("headline")]
    public string Headline { get; set; } = new(
        "Crafting high-performance, secure web applications with ASP.NET Core, C#, and MongoDB.");

    [BsonElement("shortBio")]
    public string ShortBio { get; set; } = new(
        "Computer and Information Science Student / Software Engineer focused on building robust architectures, scalable APIs, and seamless user experiences.");

    [BsonElement("aboutMe")]
    public string AboutMe { get; set; } = new(
        "I am Fady Girgis Youssef, a passionate Full-Stack Developer and Computer & Information Science student/engineer. I specialize in designing and engineering resilient, enterprise-grade applications using C#, ASP.NET Core MVC/WebAPI, and MongoDB. With a deep foundation in algorithms, data structures, and clean architecture, I build maintainable solutions with clean code practices, robust security standards, and high performance.");

    [BsonElement("academicBackground")]
    public string AcademicBackground { get; set; } = new(
        "Computer and Information Science Student / Software Engineer");

    [BsonElement("avatarUrl")]
    public string AvatarUrl { get; set; } = "/images/profile.jpg";

    [BsonElement("yearsOfExperience")]
    public int YearsOfExperience { get; set; } = 3;

    [BsonElement("completedProjectsCount")]
    public int CompletedProjectsCount { get; set; } = 15;

    [BsonElement("primaryEmail")]
    public string PrimaryEmail { get; set; } = "fadyjrjs891@gmail.com";

    [BsonElement("phoneNumber")]
    public string PhoneNumber { get; set; } = "+20 120 000 0000";

    [BsonElement("whatsAppNumber")]
    public string WhatsAppNumber { get; set; } = "+201200000000";

    [BsonElement("location")]
    public string Location { get; set; } = new("Cairo, Egypt");

    [BsonElement("isAvailableForHire")]
    public bool IsAvailableForHire { get; set; } = true;

    [BsonElement("seoTitle")]
    public string SeoTitle { get; set; } = new(
        "Fady Girgis Youssef | Full-Stack Developer");

    [BsonElement("seoDescription")]
    public string SeoDescription { get; set; } = new(
        "Official portfolio of Fady Girgis Youssef, Full-Stack Developer & Computer and Information Science Engineer.");
}
