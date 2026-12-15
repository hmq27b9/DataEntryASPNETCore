// middleware/jwtAuthMiddleware.cs
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace DataEntryApp.middleware
{
    public class JwtAuthMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly TokenValidationParameters _params;

        public JwtAuthMiddleware(RequestDelegate next, IConfiguration cfg)
        {
            _next = next;
            var secret = cfg["JWT_SECRET"]
                         ?? throw new InvalidOperationException("JWT_SECRET missing from .env");
            _params = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = cfg["JWT_ISSUER"]   ?? "DataEntryApp",
                ValidAudience = cfg["JWT_AUDIENCE"] ?? "DataEntryApp",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                ClockSkew = TimeSpan.Zero,
            };
        }

        public async Task Invoke(HttpContext ctx)
        {
            var header = ctx.Request.Headers.Authorization.ToString();
            string? token = header.StartsWith("Bearer ") ? header["Bearer ".Length..] : null;
            token ??= ctx.Request.Cookies["token"];

            if (string.IsNullOrEmpty(token))
            {
                ctx.Response.StatusCode = 401;
                await ctx.Response.WriteAsJsonAsync(new { error = "No token provided" });
                return;
            }

            try
            {
                ctx.User = new JwtSecurityTokenHandler().ValidateToken(token, _params, out _);
            }
            catch
            {
                ctx.Response.StatusCode = 403;
                await ctx.Response.WriteAsJsonAsync(new { error = "Invalid token" });
                return;
            }

            await _next(ctx);
        }
    }
}