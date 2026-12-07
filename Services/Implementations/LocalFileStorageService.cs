using Portfolio.Services.Interfaces;

namespace Portfolio.Services.Implementations;

public class LocalFileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<LocalFileStorageService> _logger;

    // Known magic header bytes for validation
    private static readonly Dictionary<string, byte[]> MagicBytes = new(StringComparer.OrdinalIgnoreCase)
    {
        { ".jpg", new byte[] { 0xFF, 0xD8, 0xFF } },
        { ".jpeg", new byte[] { 0xFF, 0xD8, 0xFF } },
        { ".png", new byte[] { 0x89, 0x50, 0x4E, 0x47 } },
        { ".webp", new byte[] { 0x52, 0x49, 0x46, 0x46 } }, // RIFF
        { ".pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 } }  // %PDF
    };

    public LocalFileStorageService(IWebHostEnvironment env, ILogger<LocalFileStorageService> logger)
    {
        _env = env;
        _logger = logger;
    }

    public async Task<(bool Success, string ErrorMessage, string? RelativeUrl)> SaveFileAsync(
        IFormFile file, string subFolder, string[] allowedExtensions, long maxSizeBytes = 5242880)
    {
        if (file == null || file.Length == 0)
        {
            return (false, "File is empty or not provided.", null);
        }

        if (file.Length > maxSizeBytes)
        {
            return (false, $"File size exceeds limit of {maxSizeBytes / (1024 * 1024)} MB.", null);
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
        {
            return (false, $"File extension '{ext}' is not permitted.", null);
        }

        // Verify magic bytes
        if (MagicBytes.TryGetValue(ext, out var expectedBytes))
        {
            using var stream = file.OpenReadStream();
            var header = new byte[expectedBytes.Length];
            var bytesRead = await stream.ReadAsync(header.AsMemory(0, expectedBytes.Length));
            if (bytesRead < expectedBytes.Length)
            {
                return (false, "Invalid file format.", null);
            }

            for (int i = 0; i < expectedBytes.Length; i++)
            {
                if (header[i] != expectedBytes[i])
                {
                    return (false, "File content does not match its extension signature.", null);
                }
            }
        }

        // Safe unique file name
        var safeFileName = $"{Guid.NewGuid():N}{ext}";
        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", subFolder);
        Directory.CreateDirectory(uploadDir);

        var physicalPath = Path.Combine(uploadDir, safeFileName);
        using (var destStream = new FileStream(physicalPath, FileMode.Create))
        {
            await file.CopyToAsync(destStream);
        }

        var relativeUrl = $"/uploads/{subFolder}/{safeFileName}".Replace("\\", "/");
        return (true, string.Empty, relativeUrl);
    }

    public Task<bool> DeleteFileAsync(string relativeUrl)
    {
        if (string.IsNullOrWhiteSpace(relativeUrl)) return Task.FromResult(false);

        try
        {
            var cleanRelative = relativeUrl.TrimStart('/').Replace("/", "\\");
            var fullPath = Path.Combine(_env.WebRootPath, cleanRelative);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return Task.FromResult(true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file: {RelativeUrl}", relativeUrl);
        }

        return Task.FromResult(false);
    }
}
