using LuxeWear.Domain.Constants;
using LuxeWear.Infrastructure.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace LuxeWear.Web.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = Roles.SuperAdmin)]
public class ApiController : Controller
{
    private readonly JwtSettings _jwt;
    private readonly IConfiguration _configuration;

    public ApiController(IOptions<JwtSettings> jwt, IConfiguration configuration)
    {
        _jwt = jwt.Value;
        _configuration = configuration;
    }

    public IActionResult Index()
    {
        ViewBag.Issuer = _jwt.Issuer;
        ViewBag.Audience = _jwt.Audience;
        ViewBag.DurationInMinutes = _jwt.DurationInMinutes;
        ViewBag.KeyConfigured = !string.IsNullOrWhiteSpace(_jwt.Key);
        ViewBag.ApiDocsPath = "/swagger";
        ViewBag.ApiBaseHint = _configuration["Api:BaseUrl"] ?? "https://localhost:7xxx/api/v1";
        return View();
    }
}
