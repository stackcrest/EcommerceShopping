using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace LuxeWear.Web.Helpers;

public static class ProfilePhotoHelper
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif"
    };

    public static async Task<(bool Success, string? Url, string? Error)> TryUploadAsync(
        IFormFile? file,
        IFileStorageService storage,
        string? previousUrl,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length <= 0)
            return (true, previousUrl, null);

        if (file.Length > 3 * 1024 * 1024)
            return (false, previousUrl, "Profile photo must be 3 MB or smaller.");

        var ext = Path.GetExtension(file.FileName);
        var contentTypeOk = !string.IsNullOrWhiteSpace(file.ContentType) && AllowedContentTypes.Contains(file.ContentType);
        var extensionOk = AllowedExtensions.Contains(ext);
        if (!contentTypeOk && !extensionOk)
            return (false, previousUrl, "Use a JPG, PNG, WEBP, or GIF image.");

        await using var stream = file.OpenReadStream();
        var url = await storage.UploadAsync(
            stream,
            file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "image/jpeg" : file.ContentType,
            "profiles",
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(previousUrl)
            && previousUrl.StartsWith("/uploads/profiles/", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(previousUrl, url, StringComparison.OrdinalIgnoreCase))
        {
            try { await storage.DeleteAsync(previousUrl, cancellationToken); }
            catch { /* ignore cleanup failures */ }
        }

        return (true, url, null);
    }
}
