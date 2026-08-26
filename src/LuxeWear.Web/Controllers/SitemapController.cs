using System.Text;
using System.Xml.Linq;
using LuxeWear.Application.DTOs.Catalog;
using LuxeWear.Application.DTOs.Cms;
using LuxeWear.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace LuxeWear.Web.Controllers;

public class SitemapController : Controller
{
    private readonly ICmsService _cms;
    private readonly IProductService _products;
    private readonly IBlogService _blog;
    private readonly IMemoryCache _cache;

    public SitemapController(
        ICmsService cms,
        IProductService products,
        IBlogService blog,
        IMemoryCache cache)
    {
        _cms = cms;
        _products = products;
        _blog = blog;
        _cache = cache;
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var seo = await _cache.GetOrCreateAsync("lw:seo-settings", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5);
            var result = await _cms.GetWebsiteSettingsAsync(cancellationToken);
            return SeoSettingsDto.FromSettings(result.Data ?? Array.Empty<WebsiteSettingDto>());
        }) ?? new SeoSettingsDto();

        if (!seo.SitemapEnabled)
            return NotFound();

        var baseUrl = string.IsNullOrWhiteSpace(seo.CanonicalBaseUrl)
            ? $"{Request.Scheme}://{Request.Host}"
            : seo.CanonicalBaseUrl.TrimEnd('/');

        var urls = new List<(string Loc, string Changefreq, string Priority)>
        {
            ($"{baseUrl}/", "daily", "1.0"),
            ($"{baseUrl}/Shop", "daily", "0.9"),
            ($"{baseUrl}/Brand", "weekly", "0.7"),
            ($"{baseUrl}/Blog", "weekly", "0.7")
        };

        var products = await _products.GetFilteredAsync(new ProductFilterDto
        {
            Page = 1,
            PageSize = 500
        }, cancellationToken);

        foreach (var p in products.Data?.Items ?? Array.Empty<ProductListDto>())
        {
            if (string.IsNullOrWhiteSpace(p.Slug)) continue;
            urls.Add(($"{baseUrl}/Shop/Details?slug={Uri.EscapeDataString(p.Slug)}", "weekly", "0.8"));
        }

        // Prefer clean slug routes if convention uses /Shop/Details/{slug}
        // Re-map after checking - Details(string slug) typically binds from route or query.

        var posts = await _blog.GetPublishedAsync(1, 200, cancellationToken);
        foreach (var post in posts.Data?.Items ?? Array.Empty<BlogPostDto>())
        {
            if (string.IsNullOrWhiteSpace(post.Slug)) continue;
            urls.Add(($"{baseUrl}/Blog/Details?slug={Uri.EscapeDataString(post.Slug)}", "monthly", "0.6"));
        }

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", "yes"),
            new XElement(ns + "urlset",
                urls.Select(u => new XElement(ns + "url",
                    new XElement(ns + "loc", u.Loc),
                    new XElement(ns + "changefreq", u.Changefreq),
                    new XElement(ns + "priority", u.Priority)
                ))
            )
        );

        return Content(doc.Declaration + doc.ToString(), "application/xml", Encoding.UTF8);
    }
}
