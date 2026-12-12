using DataEntryApp.controllers;

namespace DataEntryApp.routes
{
    public static class dataEntryPostgresRoutes
    {
        public static void map(WebApplication app)
        {
            var g = app.MapGroup("/api/data-entry-postgres");
            g.MapGet   ("/",      dataEntryPostgresController.list);
            g.MapPost  ("/",      dataEntryPostgresController.create);
            g.MapPut   ("/{id}",  dataEntryPostgresController.update);
            g.MapDelete("/{id}",  dataEntryPostgresController.remove);
        }
    }
}