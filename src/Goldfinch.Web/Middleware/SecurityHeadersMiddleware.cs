using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Goldfinch.Web.Middleware;

/// <summary>
/// Adds the security response headers. The Content-Security-Policy is managed in the CSP admin module.
/// </summary>
public class SecurityHeadersMiddleware
{
    /// <summary>
    /// Denies browser features the site never uses. Features the YouTube embed asks for
    /// (autoplay, fullscreen, encrypted-media, picture-in-picture, accelerometer, gyroscope,
    /// clipboard-write) are left alone.
    /// </summary>
    internal const string PermissionsPolicy =
        "camera=(), microphone=(), geolocation=(), payment=(), usb=(), serial=(), hid=(), "
        + "midi=(), magnetometer=(), display-capture=()";

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        // Set, not append: status code pages re-execute the pipeline for the same response,
        // so this middleware can run twice per request.
        var headers = context.Response.Headers;
        headers.XFrameOptions = "SAMEORIGIN";
        headers.XContentTypeOptions = "nosniff";
        headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = PermissionsPolicy;

        return _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    /// <summary>
    /// Adds the security headers middleware. The CSP comes from the CSP admin module.
    /// Register it before static files so CSS, JS and images get the headers too.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeadersMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
