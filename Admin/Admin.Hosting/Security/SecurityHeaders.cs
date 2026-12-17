using Microsoft.AspNetCore.Http;

namespace Admin.Hosting.Security;

/// <summary>
/// Headers on every response. No Content-Security-Policy beyond frame-ancestors: the legacy views carry inline scripts
/// and a CDN script, and a strict policy would need every view rewritten (see the phase 6 notes).
/// </summary>
internal sealed class SecurityHeaders(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "SAMEORIGIN";
        headers.ContentSecurityPolicy = "frame-ancestors 'self'";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        return next(context);
    }
}
