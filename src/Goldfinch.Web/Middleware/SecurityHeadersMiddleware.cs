using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Goldfinch.Web.Middleware;

/// <summary>
/// Adds the security response headers that aren't managed in the CSP admin module.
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

    /// <summary>
    /// Directives the CSP admin module can't express. Sent as a second policy: browsers enforce
    /// every policy they receive, so this only adds restrictions to the one the module sends.
    /// </summary>
    internal const string HardeningContentSecurityPolicy =
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'self'";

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

        // The CSP module writes its header later in the pipeline, so add this policy as the
        // response starts, alongside whatever the module sent.
        context.Response.OnStarting(static state =>
        {
            var responseHeaders = (IHeaderDictionary)state;
            if (!responseHeaders.ContentSecurityPolicy.Contains(HardeningContentSecurityPolicy))
            {
                responseHeaders.Append(HeaderNames.ContentSecurityPolicy, HardeningContentSecurityPolicy);
            }

            return Task.CompletedTask;
        }, headers);

        return _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    /// <summary>
    /// Adds the security headers middleware (everything except the admin-managed CSP).
    /// Register it before static files so CSS, JS and images get the headers too.
    /// </summary>
    public static IApplicationBuilder UseSecurityHeadersMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
