namespace Portfolio.Services.Interfaces;

public interface ISecurityLogger
{
    Task LogAsync(string eventName, string ipAddress, string userAgent, string details, string? attemptedEmail = null);
}
