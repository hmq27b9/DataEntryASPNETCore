using DataEntryApp.middleware;
using DataEntryApp.routes;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using System.Text;

DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddControllers();

var secret   = builder.Configuration["JWT_SECRET"]
               ?? throw new InvalidOperationException("JWT_SECRET missing from .env");
var issuer   = builder.Configuration["JWT_ISSUER"]   ?? "DataEntryApp";
var audience = builder.Configuration["JWT_AUDIENCE"] ?? "DataEntryApp";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            ClockSkew = TimeSpan.Zero,
        };
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                if (ctx.Request.Cookies.TryGetValue("token", out var t))
                    ctx.Token = t;
                return Task.CompletedTask;
            },
        };
    });

var app = builder.Build();

// app.UseHttpsRedirection();

var viewsProvider = new PhysicalFileProvider(
    Path.Combine(builder.Environment.ContentRootPath, "views"));

// Serve /views/** (header.html, etc.) as static content.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = viewsProvider,
    RequestPath = "/views",
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Guard the API routes that need auth (mirrors router.use(authMiddleware) in Express).
app.UseWhen(
    ctx => ctx.Request.Path.StartsWithSegments("/api/data-entry-postgres")
        || ctx.Request.Path.StartsWithSegments("/api/auth/me"),
    b => b.UseMiddleware<jwtAuthMiddleware>());

// Page routes — replaces routeConfig.cs
app.MapGet("/", ctx => { ctx.Response.Redirect("/dashboard"); return Task.CompletedTask; });

app.MapGet("/login", ctx =>
{
    ctx.Response.ContentType = "text/html";
    return ctx.Response.SendFileAsync(Path.Combine(builder.Environment.ContentRootPath, "views", "starterPages", "login.html"));
});

app.MapGet("/dashboard", ctx =>
{
    ctx.Response.ContentType = "text/html";
    return ctx.Response.SendFileAsync(Path.Combine(builder.Environment.ContentRootPath, "views", "starterPages", "dashboard.html"));
});

app.MapGet("/data-entry-postgres", ctx =>
{
    ctx.Response.ContentType = "text/html";
    return ctx.Response.SendFileAsync(Path.Combine(builder.Environment.ContentRootPath, "views", "dataEntryPostgresPages", "data-entry-postgres.html"));
});

// API routes
authRoutes.map(app);
dataEntryPostgresRoutes.map(app);

app.Run();