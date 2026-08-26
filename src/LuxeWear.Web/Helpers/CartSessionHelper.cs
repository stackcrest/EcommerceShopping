namespace LuxeWear.Web.Helpers;

public static class CartSessionHelper
{
    public const string SessionKey = "LuxeWear.CartSessionId";
    public const string CompareKey = "LuxeWear.CompareIds";

    public static string GetOrCreateSessionId(HttpContext httpContext)
    {
        var id = httpContext.Session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(id))
        {
            id = Guid.NewGuid().ToString("N");
            httpContext.Session.SetString(SessionKey, id);
        }

        return id;
    }

    public static List<Guid> GetCompareIds(HttpContext httpContext)
    {
        var raw = httpContext.Session.GetString(CompareKey);
        if (string.IsNullOrWhiteSpace(raw))
            return new List<Guid>();

        return raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
            .Where(g => g != Guid.Empty)
            .Distinct()
            .ToList();
    }

    public static void SetCompareIds(HttpContext httpContext, IEnumerable<Guid> ids)
    {
        var value = string.Join(",", ids.Distinct().Take(4));
        httpContext.Session.SetString(CompareKey, value);
    }
}
