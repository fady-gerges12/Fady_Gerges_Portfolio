using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using MongoDB.Driver;
using Portfolio.Models.Domain;
using Portfolio.Services.Interfaces;

namespace Portfolio.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly IMongoDbContext _dbContext;
    private readonly ISecurityLogger _securityLogger;
    private readonly IEmailNotificationService _emailService;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IMongoDbContext dbContext,
        ISecurityLogger securityLogger,
        IEmailNotificationService emailService,
        ILogger<AuthService> logger)
    {
        _dbContext = dbContext;
        _securityLogger = securityLogger;
        _emailService = emailService;
        _logger = logger;
    }

    public string HashPassword(string password)
    {
        var salt = new byte[16];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(salt);
        }

        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            DegreeOfParallelism = 4,
            MemorySize = 65536, // 64 MB
            Iterations = 3
        };

        var hash = argon2.GetBytes(32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string password, string storedHash)
    {
        try
        {
            var parts = storedHash.Split(':');
            if (parts.Length != 2) return false;

            var salt = Convert.FromBase64String(parts[0]);
            var expectedHash = Convert.FromBase64String(parts[1]);

            using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
            {
                Salt = salt,
                DegreeOfParallelism = 4,
                MemorySize = 65536,
                Iterations = 3
            };

            var computedHash = argon2.GetBytes(32);
            return CryptographicOperations.FixedTimeEquals(expectedHash, computedHash);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying password hash.");
            return false;
        }
    }

    public async Task<(bool Success, string ErrorMessage, AdminUser? User)> ValidateUserAsync(
        string email, string password, string ipAddress, string userAgent)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();

        var user = await _dbContext.AdminUsers
            .Find(u => u.Email.ToLower() == normalizedEmail)
            .FirstOrDefaultAsync();

        if (user == null)
        {
            await _securityLogger.LogAsync("LoginFailure", ipAddress, userAgent, $"Login attempt with unrecognized email: {email}", email);
            _ = _emailService.SendSecurityAlertAsync("Unrecognized Email Login Attempt", $"Attempted email: {email}, IP: {ipAddress}, UserAgent: {userAgent}");
            return (false, "Invalid credentials.", null);
        }

        // Check Lockout
        if (user.LockoutEndUtc.HasValue && user.LockoutEndUtc.Value > DateTime.UtcNow)
        {
            var remaining = (int)Math.Ceiling((user.LockoutEndUtc.Value - DateTime.UtcNow).TotalMinutes);
            await _securityLogger.LogAsync("LockedOutLoginAttempt", ipAddress, userAgent, $"Attempt while account locked. Remaining: {remaining} mins.", email);
            return (false, $"Account is locked due to repeated failures. Try again in {remaining} minute(s).", null);
        }

        if (!VerifyPassword(password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                var lockoutMinutes = user.FailedLoginAttempts >= 10 ? 60 : 15;
                user.LockoutEndUtc = DateTime.UtcNow.AddMinutes(lockoutMinutes);
                _ = _emailService.SendSecurityAlertAsync("Account Lockout Triggered", 
                    $"Account {user.Email} has been locked for {lockoutMinutes} minutes following {user.FailedLoginAttempts} failed attempts. IP: {ipAddress}");
            }

            await _dbContext.AdminUsers.ReplaceOneAsync(u => u.Id == user.Id, user);
            await _securityLogger.LogAsync("LoginFailure", ipAddress, userAgent, $"Failed password attempt for {email}. Count: {user.FailedLoginAttempts}", email);
            _ = _emailService.SendSecurityAlertAsync("Failed Admin Login Attempt", $"Failed password attempt for {email}. IP: {ipAddress}");

            return (false, "Invalid credentials.", null);
        }

        // Login Success
        user.FailedLoginAttempts = 0;
        user.LockoutEndUtc = null;
        user.LastLoginDate = DateTime.UtcNow;
        user.LastKnownIp = ipAddress;
        await _dbContext.AdminUsers.ReplaceOneAsync(u => u.Id == user.Id, user);

        await _securityLogger.LogAsync("LoginSuccess", ipAddress, userAgent, $"Admin logged in successfully: {email}", email);
        _ = _emailService.SendSecurityAlertAsync("Admin Login Successful", $"Admin {email} signed in from IP: {ipAddress}");

        return (true, string.Empty, user);
    }

    public async Task<(bool Success, string ErrorMessage)> ChangePasswordAsync(
        string email, string currentPassword, string newPassword)
    {
        var normalizedEmail = (email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await _dbContext.AdminUsers
            .Find(u => u.Email.ToLower() == normalizedEmail)
            .FirstOrDefaultAsync();

        if (user == null) return (false, "User not found.");

        if (!VerifyPassword(currentPassword, user.PasswordHash))
        {
            return (false, "Current password is incorrect.");
        }

        if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 10)
        {
            return (false, "New password must be at least 10 characters long.");
        }

        user.PasswordHash = HashPassword(newPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N"); // Invalidates all other sessions
        user.UpdatedAt = DateTime.UtcNow;

        await _dbContext.AdminUsers.ReplaceOneAsync(u => u.Id == user.Id, user);
        _ = _emailService.SendSecurityAlertAsync("Admin Password Changed", $"Password for account {email} was successfully updated.");

        return (true, string.Empty);
    }

    public Task SignOutAsync()
    {
        return Task.CompletedTask;
    }
}
