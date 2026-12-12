using DataEntryApp.controllers;

namespace DataEntryApp.routes
{
    public static class authRoutes
    {
        public static void map(WebApplication app)
        {
            var g = app.MapGroup("/api/auth");
            g.MapPost("/login",  authController.login);
            g.MapPost("/logout", authController.logout);
            g.MapGet ("/me",     authController.me);
        }
    }
}