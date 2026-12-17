using Microsoft.AspNetCore.Http;

namespace Admin.Hosting.Security;

/// <summary>
/// Refuses a state-changing request (POST, PUT, PATCH, DELETE) whose Origin header names another site. The legacy views
/// post with jQuery and no antiforgery token; this check and the SameSite=Lax sign-in cookie stop cross-site posts
/// without changing those scripts. Forms of the new code (sign-in, sign-out) also carry an antiforgery token.
/// </summary>
internal sealed class SameOriginPosts(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var request = context.Request;
        if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) ||
            HttpMethods.IsOptions(request.Method) || HttpMethods.IsTrace(request.Method))
        {
            return next(context);
        }

        var origin = request.Headers.Origin.ToString();
        if (origin.Length == 0 || IsSameOrigin(origin, request))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    internal static bool IsSameOrigin(string origin, HttpRequest request) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
        string.Equals(uri.Scheme, request.Scheme, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(uri.Authority, request.Host.Value, StringComparison.OrdinalIgnoreCase);
}
