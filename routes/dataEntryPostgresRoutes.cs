// routes/dataEntryPostgresRoutes.cs
using DataEntryApp.controllers;

namespace DataEntryApp.routes
{
    public static class DataEntryPostgresRoutes
    {
        public static void Map(WebApplication app)
        {
            app.MapGet("/data-entry-postgres", ctx =>
            {
                ctx.Response.ContentType = "text/html";
                return ctx.Response.SendFileAsync(
                    Path.Combine(app.Environment.ContentRootPath,
                                 "views", "dataEntryPostgresPages", "dataEntryPostgres.html"));
            });

            var g = app.MapGroup("/api/data-entry-postgres");
            g.MapGet   ("/",      DataEntryPostgresController.List);
            g.MapPost  ("/",      DataEntryPostgresController.Create);
            g.MapPut   ("/{id}",  DataEntryPostgresController.Update);
            g.MapDelete("/{id}",  DataEntryPostgresController.Remove);
        }
    }
}