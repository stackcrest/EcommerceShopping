using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Web.Controllers;

[Authorize]
[ApiController]
[Route("Location")]
public class LocationController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<LocationController> _logger;

    public LocationController(IHttpClientFactory httpClientFactory, ILogger<LocationController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    [HttpGet("ReverseGeocode")]
    public async Task<IActionResult> ReverseGeocode([FromQuery] double lat, [FromQuery] double lng, CancellationToken cancellationToken)
    {
        if (lat is < -90 or > 90 || lng is < -180 or > 180)
            return BadRequest(new { success = false, message = "Invalid coordinates." });

        try
        {
            var client = _httpClientFactory.CreateClient("Nominatim");
            var url = $"https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat={lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&lon={lng.ToString(System.Globalization.CultureInfo.InvariantCulture)}&addressdetails=1";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.UserAgent.ParseAdd("LuxeWearEcommerce/1.0 (checkout-address)");
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Nominatim reverse geocode failed with {Status}", response.StatusCode);
                return StatusCode((int)response.StatusCode, new { success = false, message = "Unable to resolve location." });
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = doc.RootElement;
            if (!root.TryGetProperty("address", out var address))
                return Ok(new { success = false, message = "No address found for this location." });

            string? Get(params string[] keys)
            {
                foreach (var key in keys)
                {
                    if (address.TryGetProperty(key, out var prop))
                    {
                        var value = prop.GetString();
                        if (!string.IsNullOrWhiteSpace(value))
                            return value;
                    }
                }
                return null;
            }

            var line1Parts = new[]
            {
                Get("house_number"),
                Get("road", "pedestrian", "footway", "path"),
                Get("neighbourhood", "suburb", "quarter", "residential")
            }.Where(p => !string.IsNullOrWhiteSpace(p));

            var line1 = string.Join(", ", line1Parts);
            if (string.IsNullOrWhiteSpace(line1))
                line1 = root.TryGetProperty("display_name", out var display) ? display.GetString() ?? "" : "";

            var line2 = Get("suburb", "neighbourhood", "city_district");
            var city = Get("city", "town", "village", "municipality", "county") ?? "";
            var state = Get("state", "region", "state_district") ?? "";
            var postal = Get("postcode") ?? "";
            var country = Get("country") ?? "India";

            return Ok(new
            {
                success = true,
                addressLine1 = line1,
                addressLine2 = line2,
                city,
                state,
                postalCode = postal,
                country,
                latitude = lat,
                longitude = lng,
                displayName = root.TryGetProperty("display_name", out var dn) ? dn.GetString() : null
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reverse geocode failed");
            return StatusCode(502, new { success = false, message = "Location lookup failed. Please enter the address manually." });
        }
    }
}
