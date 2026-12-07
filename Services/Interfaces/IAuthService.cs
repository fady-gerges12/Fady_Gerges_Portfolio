using Portfolio.Models.Domain;

namespace Portfolio.Services.Interfaces;

public interface IAuthService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string storedHash);
    Task<(bool Success, string ErrorMessage, AdminUser? User)> ValidateUserAsync(string email, string password, string ipAddress, string userAgent);
    Task<(bool Success, string ErrorMessage)> ChangePasswordAsync(string email, string currentPassword, string newPassword);
    Task SignOutAsync();
}
