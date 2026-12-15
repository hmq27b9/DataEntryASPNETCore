// routes/dataEntryMongoRoutes.cs
using DataEntryApp.controllers;

namespace DataEntryApp.routes
{
    public static class DataEntryMongoRoutes
    {
        public static void Map(WebApplication app)
        {
            app.MapGet("/data-entry-mongo", ctx =>
            {
                ctx.Response.ContentType = "text/html";
                return ctx.Response.SendFileAsync(
                    Path.Combine(app.Environment.ContentRootPath,
                                 "views", "dataEntryMongoPages", "dataEntryMongo.html"));
            });

            var g = app.MapGroup("/api/data-entry-mongo");
            g.MapGet   ("/",      DataEntryMongoController.List);
            g.MapPost  ("/",      DataEntryMongoController.Create);
            g.MapPut   ("/{id}",  DataEntryMongoController.Update);
            g.MapDelete("/{id}",  DataEntryMongoController.Remove);
        }
    }
}