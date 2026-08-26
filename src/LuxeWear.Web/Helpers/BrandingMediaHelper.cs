using System.Text;
using System.Text.RegularExpressions;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace LuxeWear.Web.Helpers;

public static class BrandingMediaHelper
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".gif", ".ico", ".svg"
    };

    private static readonly HashSet<string> ImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/jpg", "image/png", "image/webp", "image/gif",
        "image/x-icon", "image/vnd.microsoft.icon", "image/svg+xml"
    };

    public static async Task<(bool Success, string? Url, string? Error)> TryUploadAsync(
        IFormFile? file,
        IFileStorageService storage,
        string? previousUrl,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length <= 0)
            return (true, previousUrl, null);

        if (file.Length > 4 * 1024 * 1024)
            return (false, previousUrl, "File must be 4 MB or smaller.");

        var ext = Path.GetExtension(file.FileName);
        var contentTypeOk = !string.IsNullOrWhiteSpace(file.ContentType) && ImageContentTypes.Contains(file.ContentType);
        var extensionOk = ImageExtensions.Contains(ext);
        if (!contentTypeOk && !extensionOk)
            return (false, previousUrl, "Use JPG, PNG, WEBP, GIF, ICO, or SVG.");

        await using var stream = file.OpenReadStream();
        if (string.Equals(ext, ".svg", StringComparison.OrdinalIgnoreCase)
            || string.Equals(file.ContentType, "image/svg+xml", StringComparison.OrdinalIgnoreCase))
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            var svgText = await reader.ReadToEndAsync(cancellationToken);
            var sanitized = SanitizeSvg(svgText);
            if (sanitized is null)
                return (false, previousUrl, "Invalid SVG content.");

            return await SaveSvgBytesAsync(
                storage,
                Encoding.UTF8.GetBytes(sanitized),
                previousUrl,
                cancellationToken);
        }

        stream.Position = 0;
        var url = await storage.UploadAsync(
            stream,
            file.FileName,
            string.IsNullOrWhiteSpace(file.ContentType) ? "image/png" : file.ContentType,
            "branding",
            cancellationToken);

        await TryDeletePreviousAsync(storage, previousUrl, cancellationToken);
        return (true, url, null);
    }

    public static async Task<(bool Success, string? Url, string? Error)> TrySaveSvgCodeAsync(
        string? svgCode,
        IFileStorageService storage,
        string? previousUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(svgCode))
            return (true, previousUrl, null);

        var sanitized = SanitizeSvg(svgCode);
        if (sanitized is null)
            return (false, previousUrl, "SVG code must contain a valid <svg> element with no scripts or event handlers.");

        return await SaveSvgBytesAsync(
            storage,
            Encoding.UTF8.GetBytes(sanitized),
            previousUrl,
            cancellationToken);
    }

    private static async Task<(bool Success, string? Url, string? Error)> SaveSvgBytesAsync(
        IFileStorageService storage,
        byte[] bytes,
        string? previousUrl,
        CancellationToken cancellationToken)
    {
        await using var stream = new MemoryStream(bytes);
        var url = await storage.UploadAsync(stream, "brand.svg", "image/svg+xml", "branding", cancellationToken);
        await TryDeletePreviousAsync(storage, previousUrl, cancellationToken);
        return (true, url, null);
    }

    public static string? SanitizeSvg(string? svg)
    {
        if (string.IsNullOrWhiteSpace(svg))
            return null;

        svg = svg.Trim();
        if (!svg.Contains("<svg", StringComparison.OrdinalIgnoreCase))
            return null;

        if (Regex.IsMatch(svg, @"<\s*script", RegexOptions.IgnoreCase))
            return null;

        if (Regex.IsMatch(svg, @"\bon\w+\s*=", RegexOptions.IgnoreCase))
            return null;

        if (Regex.IsMatch(svg, @"javascript\s*:", RegexOptions.IgnoreCase))
            return null;

        return svg;
    }

    private static async Task TryDeletePreviousAsync(
        IFileStorageService storage,
        string? previousUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(previousUrl))
            return;

        if (!previousUrl.StartsWith("/uploads/branding/", StringComparison.OrdinalIgnoreCase))
            return;

        try { await storage.DeleteAsync(previousUrl, cancellationToken); }
        catch { /* ignore cleanup failures */ }
    }
}
