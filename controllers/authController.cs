// controllers/authController.cs
using DataEntryApp.config;
using DataEntryApp.models;
using Konscious.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace DataEntryApp.controllers
{
    public static class AuthController
    {
        public record LoginDto(string? Email, string? Password);

        public static async Task<IResult> Login(
            LoginDto dto,
            HttpContext ctx,
            IConfiguration cfg,
            PostgresConfig pg)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Password))
                return Results.BadRequest(new { error = "Email and password required" });

            User? u = null;
            await using (var c = await pg.Get().OpenConnectionAsync())
            {
                await using var cmd = new NpgsqlCommand(
                    "SELECT id, username, email, password_hash FROM users WHERE email = @e", c);
                cmd.Parameters.AddWithValue("e", dto.Email);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                    u = new User
                    {
                        Id = r.GetInt32(0),
                        Username = r.GetString(1),
                        Email = r.GetString(2),
                        PasswordHash = r.GetString(3),
                    };
            }

            if (u == null) return Results.Unauthorized();
            if (!VerifyArgon2(u.PasswordHash, dto.Password)) return Results.Unauthorized();

            var token = SignToken(u, cfg);
            ctx.Response.Cookies.Append("token", token, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = ctx.Request.IsHttps,
            });

            return Results.Ok(new
            {
                user = new { id = u.Id, username = u.Username, email = u.Email },
                token,
            });
        }

        public static IResult Me(HttpContext ctx)
        {
            if (ctx.User.Identity?.IsAuthenticated != true)
                return Results.Unauthorized();

            return Results.Ok(new
            {
                user = new
                {
                    id = ctx.User.FindFirst("id")?.Value,
                    username = ctx.User.FindFirst("username")?.Value,
                    email = ctx.User.FindFirst("email")?.Value,
                },
            });
        }

        public static IResult Logout(HttpContext ctx)
        {
            ctx.Response.Cookies.Delete("token");
            return Results.Ok(new { message = "Logged out" });
        }

        private static bool VerifyArgon2(string phc, string providedPassword)
        {
            try
            {
                if (string.IsNullOrEmpty(phc) || !phc.StartsWith("$argon2"))
                    return false;

                var parts = phc.Split('$');
                if (parts.Length != 6)
                    return false;

                var variant = parts[1];

                int m = 65536, t = 3, p = 4;
                foreach (var kv in parts[3].Split(','))
                {
                    var pair = kv.Split('=', 2);
                    if (pair.Length != 2) continue;
                    switch (pair[0])
                    {
                        case "m": m = int.Parse(pair[1]); break;
                        case "t": t = int.Parse(pair[1]); break;
                        case "p": p = int.Parse(pair[1]); break;
                    }
                }

                var salt = FromBase64UrlSafe(parts[4]);
                var expected = FromBase64UrlSafe(parts[5]);

                Argon2? hasher = variant switch
                {
                    "argon2id" => new Argon2id(Encoding.UTF8.GetBytes(providedPassword)),
                    "argon2i"  => new Argon2i(Encoding.UTF8.GetBytes(providedPassword)),
                    "argon2d"  => new Argon2d(Encoding.UTF8.GetBytes(providedPassword)),
                    _ => null,
                };
                if (hasher is null) return false;

                hasher.Salt = salt;
                hasher.MemorySize = m;
                hasher.Iterations = t;
                hasher.DegreeOfParallelism = p;

                var computed = hasher.GetBytes(expected.Length);

                return CryptographicOperations.FixedTimeEquals(computed, expected);
            }
            catch
            {
                return false;
            }
        }

        private static byte[] FromBase64UrlSafe(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4)
            {
                case 2: s += "=="; break;
                case 3: s += "="; break;
            }
            return Convert.FromBase64String(s);
        }

        private static string SignToken(User u, IConfiguration cfg)
        {
            var secret   = cfg["JWT_SECRET"]
                           ?? throw new InvalidOperationException("JWT_SECRET missing from .env");
            var issuer   = cfg["JWT_ISSUER"]   ?? "DataEntryApp";
            var audience = cfg["JWT_AUDIENCE"] ?? "DataEntryApp";

            var claims = new[]
            {
                new Claim("id", u.Id.ToString()),
                new Claim("email", u.Email),
                new Claim("username", u.Username),
            };
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddHours(1),
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
                    SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}