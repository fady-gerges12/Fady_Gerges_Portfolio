namespace Portfolio.Services.Interfaces;

public interface IEmailNotificationService
{
    Task SendSecurityAlertAsync(string subject, string body);
    Task SendContactNotificationAsync(string senderName, string senderEmail, string messageSubject, string messageBody);
}
