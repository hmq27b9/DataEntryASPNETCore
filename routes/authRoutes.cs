// routes/authRoutes.cs
using DataEntryApp.controllers;

namespace DataEntryApp.routes
{
    public static class AuthRoutes
    {
        public static void Map(WebApplication app)
        {
            var g = app.MapGroup("/api/auth");
            g.MapPost("/login",  AuthController.Login);
            g.MapPost("/logout", AuthController.Logout);
            g.MapGet ("/me",     AuthController.Me);
        }
    }
}