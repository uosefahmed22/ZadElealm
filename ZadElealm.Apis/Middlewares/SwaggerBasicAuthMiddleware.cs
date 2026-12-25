using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using ZadElealm.Apis.Helpers;

namespace ZadElealm.Apis.Middlewares
{
    /// <summary>
    /// Keeps the API documentation behind its own login. Without configured credentials it stays closed,
    /// except on a developer's machine.
    /// </summary>
    public class SwaggerBasicAuthMiddleware
    {
        private static readonly PathString[] DocumentationPaths = ["/swagger", "/scalar"];

        private readonly RequestDelegate _next;
        private readonly SwaggerAccessOptions _access;
        private readonly bool _openWithoutCredentials;

        public SwaggerBasicAuthMiddleware(
            RequestDelegate next,
            IOptions<SwaggerAccessOptions> access,
            IHostEnvironment environment)
        {
            _next = next;
            _access = access.Value;
            _openWithoutCredentials = environment.IsDevelopment() && !_access.IsConfigured;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var isDocumentation = DocumentationPaths.Any(path => context.Request.Path.StartsWithSegments(path));
            if (!isDocumentation || _openWithoutCredentials || IsAuthorized(context.Request))
            {
                await _next(context);
                return;
            }

            context.Response.Headers.WWWAuthenticate = "Basic realm=\"API documentation\"";
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }

        private bool IsAuthorized(HttpRequest request)
        {
            if (!_access.IsConfigured ||
                !AuthenticationHeaderValue.TryParse(request.Headers.Authorization, out var header) ||
                !string.Equals(header.Scheme, "Basic", StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrEmpty(header.Parameter))
            {
                return false;
            }

            var given = new byte[header.Parameter.Length];
            if (!Convert.TryFromBase64String(header.Parameter, given, out var length))
                return false;

            var expected = Encoding.UTF8.GetBytes($"{_access.Username}:{_access.Password}");
            return CryptographicOperations.FixedTimeEquals(given.AsSpan(0, length), expected);
        }
    }
}
