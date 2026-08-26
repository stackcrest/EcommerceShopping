using LuxeWear.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace LuxeWear.Api.Extensions;

public static class ControllerExtensions
{
    public static ActionResult<ApiResponse<T>> ToActionResult<T>(this ControllerBase controller, Result<T> result)
    {
        var response = ApiResponse<T>.FromResult(result);
        if (!result.Success)
            return controller.BadRequest(response);
        return controller.Ok(response);
    }

    public static ActionResult<ApiResponse> ToActionResult(this ControllerBase controller, Result result)
    {
        var response = ApiResponse.FromResult(result);
        if (!result.Success)
            return controller.BadRequest(response);
        return controller.Ok(response);
    }

    public static string? GetSessionId(this ControllerBase controller) =>
        controller.Request.Headers.TryGetValue("X-Session-Id", out var sessionId)
            ? sessionId.ToString()
            : null;
}
