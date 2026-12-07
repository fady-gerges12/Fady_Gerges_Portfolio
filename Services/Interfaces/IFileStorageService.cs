namespace Portfolio.Services.Interfaces;

public interface IFileStorageService
{
    Task<(bool Success, string ErrorMessage, string? RelativeUrl)> SaveFileAsync(IFormFile file, string subFolder, string[] allowedExtensions, long maxSizeBytes = 5242880);
    Task<bool> DeleteFileAsync(string relativeUrl);
}
