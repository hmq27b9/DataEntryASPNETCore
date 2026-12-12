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
    public static class authController
    {
        public record loginDto(string? email, string? password);

        public static async Task<IResult> login(loginDto dto, HttpContext ctx, IConfiguration cfg)
        {
            if (string.IsNullOrWhiteSpace(dto.email) || string.IsNullOrWhiteSpace(dto.password))
                return Results.BadRequest(new { error = "Email and password required" });

            User? u = null;
            await using (var c = new NpgsqlConnection(getConn(cfg)))
            {
                await c.OpenAsync();
                await using var cmd = new NpgsqlCommand(
                    "SELECT id, username, email, password_hash FROM users WHERE email = @e", c);
                cmd.Parameters.AddWithValue("e", dto.email);
                await using var r = await cmd.ExecuteReaderAsync();
                if (await r.ReadAsync())
                    u = new User
                    {
                        id = r.GetInt32(0),
                        username = r.GetString(1),
                        email = r.GetString(2),
                        passwordHash = r.GetString(3),
                    };
            }

            if (u == null) return Results.Unauthorized();

            // Argon2 PHC verify — matches `argon2.verify(user.password_hash, password)` in the Node app.
            if (!verifyArgon2(u.passwordHash, dto.password))
                return Results.Unauthorized();

            var token = signToken(u, cfg);
            ctx.Response.Cookies.Append("token", token, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = ctx.Request.IsHttps,
            });

            return Results.Ok(new
            {
                user = new { id = u.id, username = u.username, email = u.email },
                token,
            });
        }

        public static IResult me(HttpContext ctx)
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

        public static IResult logout(HttpContext ctx)
        {
            ctx.Response.Cookies.Delete("token");
            return Results.Ok(new { message = "Logged out" });
        }

        // ── Argon2 PHC verification ────────────────────────────────────────
        // Supports argon2i, argon2d, argon2id in the standard PHC string format:
        //   $argon2id$v=19$m=65536,t=3,p=4$<base64-salt>$<base64-hash>
        private static bool verifyArgon2(string phc, string providedPassword)
        {
            try
            {
                if (string.IsNullOrEmpty(phc) || !phc.StartsWith("$argon2"))
                    return false;

                var parts = phc.Split('$');
                // parts[0] = ""   (leading $)
                // parts[1] = "argon2id" | "argon2i" | "argon2d"
                // parts[2] = "v=19"
                // parts[3] = "m=...,t=...,p=..."
                // parts[4] = base64 salt
                // parts[5] = base64 hash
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

        // PHC uses base64 WITHOUT padding, but may still contain '+' and '/'
        // depending on the encoder. Accept both padded and unpadded forms.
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

        // ── connection string ─────────────────────────────────────────────
        private static string getConn(IConfiguration cfg)
        {
            var raw = cfg.GetConnectionString("PostgresConnection")
                    ?? cfg["DATABASE_URL"]
                    ?? throw new InvalidOperationException("No Postgres connection configured");

            if (raw.StartsWith("postgresql://") || raw.StartsWith("postgres://"))
            {
                var uri = new Uri(raw);
                var userInfo = uri.UserInfo.Split(':', 2);
                var builder = new NpgsqlConnectionStringBuilder
                {
                    Host = uri.Host,
                    Port = uri.Port > 0 ? uri.Port : 5432,
                    Database = uri.AbsolutePath.TrimStart('/'),
                    Username = userInfo[0],
                    Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
                    SslMode = SslMode.Disable,  // ← add this line, local PostgreSQL typically does not enable SSL
                };
                return builder.ToString();
            }

            return raw;
        }

        // ── JWT ────────────────────────────────────────────────────────────
        private static string signToken(User u, IConfiguration cfg)
        {
            var secret   = cfg["JWT_SECRET"]
                           ?? throw new InvalidOperationException("JWT_SECRET missing from .env");
            var issuer   = cfg["JWT_ISSUER"]   ?? "DataEntryApp";
            var audience = cfg["JWT_AUDIENCE"] ?? "DataEntryApp";

            var claims = new[]
            {
                new Claim("id", u.id.ToString()),
                new Claim("email", u.email),
                new Claim("username", u.username),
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