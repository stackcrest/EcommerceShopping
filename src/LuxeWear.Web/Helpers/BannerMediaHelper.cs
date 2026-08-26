using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace LuxeWear.Web.Helpers;

public static class BannerMediaHelper
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif"
    };

    private static readonly HashSet<string> ImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif"
    };

    private static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".webm", ".mov"
    };

    private static readonly HashSet<string> VideoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "video/mp4", "video/webm", "video/quicktime"
    };

    public static async Task<(bool Success, string? Url, string? Error)> TryUploadImageOrGifAsync(
        IFormFile? file,
        IFileStorageService storage,
        string? previousUrl,
        CancellationToken cancellationToken = default,
        string folder = "banners")
    {
        if (file is null || file.Length <= 0)
            return (true, previousUrl, null);

        if (file.Length > 12 * 1024 * 1024)
            return (false, previousUrl, "Image/GIF must be 12 MB or smaller.");

        var ext = Path.GetExtension(file.FileName);
        var contentTypeOk = !string.IsNullOrWhiteSpace(file.ContentType) && ImageContentTypes.Contains(file.ContentType);
        var extensionOk = ImageExtensions.Contains(ext);
        if (!contentTypeOk && !extensionOk)
            return (false, previousUrl, "Use a JPG, PNG, WEBP, or GIF file.");

        var uploadFolder = string.IsNullOrWhiteSpace(folder) ? "banners" : folder.Trim().Trim('/');

        await using var stream = file.OpenReadStream();
        var url = await storage.UploadAsync(
            stream,
            file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "image/jpeg" : file.ContentType,
            uploadFolder,
            cancellationToken);

        await TryDeletePreviousAsync(storage, previousUrl, uploadFolder, cancellationToken);
        return (true, url, null);
    }

    public static async Task<(bool Success, string? Url, string? Error)> TryUploadVideoAsync(
        IFormFile? file,
        IFileStorageService storage,
        string? previousUrl,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length <= 0)
            return (true, previousUrl, null);

        if (file.Length > 40 * 1024 * 1024)
            return (false, previousUrl, "Video must be 40 MB or smaller.");

        var ext = Path.GetExtension(file.FileName);
        var contentTypeOk = !string.IsNullOrWhiteSpace(file.ContentType) && VideoContentTypes.Contains(file.ContentType);
        var extensionOk = VideoExtensions.Contains(ext);
        if (!contentTypeOk && !extensionOk)
            return (false, previousUrl, "Use an MP4, WEBM, or MOV video.");

        await using var stream = file.OpenReadStream();
        var url = await storage.UploadAsync(
            stream,
            file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "video/mp4" : file.ContentType,
            "banners",
            cancellationToken);

        await TryDeletePreviousAsync(storage, previousUrl, "banners", cancellationToken);
        return (true, url, null);
    }

    public static bool LooksLikeVideo(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var path = url.Split('?', '#')[0];
        var ext = Path.GetExtension(path);
        return VideoExtensions.Contains(ext);
    }

    public static bool LooksLikeGif(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;
        var path = url.Split('?', '#')[0];
        return string.Equals(Path.GetExtension(path), ".gif", StringComparison.OrdinalIgnoreCase);
    }

    public static string VideoMimeType(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return "video/mp4";
        var ext = Path.GetExtension(url.Split('?', '#')[0]).ToLowerInvariant();
        return ext switch
        {
            ".webm" => "video/webm",
            ".mov" => "video/quicktime",
            _ => "video/mp4"
        };
    }

    private static async Task TryDeletePreviousAsync(
        IFileStorageService storage,
        string? previousUrl,
        string folder,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(previousUrl))
            return;

        var prefix = $"/uploads/{folder.Trim().Trim('/')}/";
        if (!previousUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            && !previousUrl.StartsWith("/uploads/banners/", StringComparison.OrdinalIgnoreCase)
            && !previousUrl.StartsWith("/uploads/catalog/", StringComparison.OrdinalIgnoreCase))
            return;

        try { await storage.DeleteAsync(previousUrl, cancellationToken); }
        catch { /* ignore cleanup failures */ }
    }
}
