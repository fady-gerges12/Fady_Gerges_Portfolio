using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Caching.Memory;
using Portfolio.Services.Interfaces;

namespace Portfolio.Services.Implementations;

public class EmailNotificationService : IEmailNotificationService
{
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly ILogger<EmailNotificationService> _logger;

    public EmailNotificationService(
        IConfiguration configuration,
        IMemoryCache cache,
        ILogger<EmailNotificationService> logger)
    {
        _configuration = configuration;
        _cache = cache;
        _logger = logger;
    }

    public async Task SendSecurityAlertAsync(string subject, string body)
    {
        var cacheKey = $"security_alert_{subject}_{body.GetHashCode()}";
        if (_cache.TryGetValue(cacheKey, out _))
        {
            _logger.LogInformation("Security alert throttled: {Subject}", subject);
            return;
        }

        _cache.Set(cacheKey, true, TimeSpan.FromMinutes(5));

        var recipient = GetConfigValue("NOTIFICATION_RECIPIENT_EMAIL", "Email:Recipient");
        if (string.IsNullOrWhiteSpace(recipient))
        {
            _logger.LogWarning("NOTIFICATION_RECIPIENT_EMAIL is not configured. Security alert skipped: {Subject}", subject);
            return;
        }

        var html = $@"
        <div style='font-family: Arial, sans-serif; background: #0f172a; color: #f8fafc; padding: 24px; border-radius: 8px;'>
            <h2 style='color: #ef4444; border-bottom: 1px solid rgba(255,255,255,0.1); padding-bottom: 12px;'>
                🛡️ Portfolio Security Alert: {subject}
            </h2>
            <p style='color: #cbd5e1; font-size: 15px; line-height: 1.6;'>{body}</p>
            <div style='margin-top: 20px; font-size: 12px; color: #64748b;'>
                Timestamp (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC<br/>
                Server: Fady Girgis Portfolio System
            </div>
        </div>";

        await SendEmailAsync(recipient, $"[SECURITY] {subject}", html);
    }

    public async Task SendContactNotificationAsync(string senderName, string senderEmail, string messageSubject, string messageBody)
    {
        var recipient = GetConfigValue("NOTIFICATION_RECIPIENT_EMAIL", "Email:Recipient");
        if (string.IsNullOrWhiteSpace(recipient))
        {
            _logger.LogWarning("NOTIFICATION_RECIPIENT_EMAIL is not configured. Contact notification skipped: {Subject}", messageSubject);
            return;
        }

        var html = $@"
        <div style='font-family: Arial, sans-serif; background: #0f172a; color: #f8fafc; padding: 24px; border-radius: 8px;'>
            <h2 style='color: #38bdf8; border-bottom: 1px solid rgba(255,255,255,0.1); padding-bottom: 12px;'>
                ✉️ New Contact Message from {senderName}
            </h2>
            <p><strong>From:</strong> {senderName} ({senderEmail})</p>
            <p><strong>Subject:</strong> {messageSubject}</p>
            <div style='background: #1e293b; padding: 16px; border-radius: 6px; color: #e2e8f0; margin-top: 12px;'>
                {messageBody}
            </div>
            <div style='margin-top: 20px; font-size: 12px; color: #64748b;'>
                Timestamp (UTC): {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC
            </div>
        </div>";

        await SendEmailAsync(recipient, $"Portfolio Contact: {messageSubject}", html);
    }

    private string? GetConfigValue(params string[] keys) =>
        keys.Select(k => _configuration[k]).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    private async Task SendEmailAsync(string recipient, string subject, string htmlContent)
    {
        try
        {
            var host = GetConfigValue("SMTP_HOST", "Email:SmtpHost");
            var portString = GetConfigValue("SMTP_PORT", "Email:SmtpPort");
            var username = GetConfigValue("SMTP_USERNAME", "Email:Username");
            var password = GetConfigValue("SMTP_PASSWORD", "Email:Password");
            var senderEmail = GetConfigValue("SMTP_SENDER_EMAIL", "Email:SenderEmail") ?? "no-reply@example.com";
            var senderName = GetConfigValue("SMTP_SENDER_NAME", "Email:SenderName") ?? "Portfolio Bot";

            if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                _logger.LogWarning("SMTP credentials not fully configured. Email skipped: {Subject}", subject);
                return;
            }

            var port = int.TryParse(portString, out var p) ? p : 587;

            using var mail = new MailMessage();
            mail.From = new MailAddress(senderEmail, senderName);
            mail.To.Add(new MailAddress(recipient));
            mail.Subject = subject;
            mail.Body = htmlContent;
            mail.IsBodyHtml = true;

            using var client = new SmtpClient(host, port);
            client.Credentials = new NetworkCredential(username, password);
            client.EnableSsl = true;

            await client.SendMailAsync(mail);
            _logger.LogInformation("Email sent successfully to {Recipient}: {Subject}", recipient, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email: {Subject}", subject);
        }
    }
}
