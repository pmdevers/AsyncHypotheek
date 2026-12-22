using MinimalKafka;

namespace AsyncHypotheek.Developer.Features.Developer;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapDeveloper()
        {
            app.MapTopic("medewerker-events", DeveloperWorkflowObserver.HandleMedewerkerAsync);
            app.MapTopic("medewerker-errors", DeveloperWorkflowObserver.HandleErrorAsync);
            app.MapTopic("user-events", DeveloperWorkflowObserver.HandleUserAsync);
            app.MapTopic("user-errors", DeveloperWorkflowObserver.HandleErrorAsync);

            var group = app.MapGroup("/api/developer").WithTags("Developer").RequireHost("*");
            group.MapGet(DeveloperWorkflowEndpoints.ActionsRoute, DeveloperWorkflowEndpoints.Actions);
            group.MapPost(DeveloperWorkflowEndpoints.StartRoute, DeveloperWorkflowEndpoints.StartAsync);
            group.MapGet(DeveloperWorkflowEndpoints.RecentRoute, DeveloperWorkflowEndpoints.RecentAsync);
            group.MapGet(DeveloperWorkflowEndpoints.DetailRoute, DeveloperWorkflowEndpoints.DetailAsync);
            group.MapPost(DeveloperWorkflowEndpoints.ReconcileRoute, DeveloperWorkflowEndpoints.ReconcileAsync);
            group.MapPost(DeveloperWorkflowEndpoints.CleanupRoute, DeveloperWorkflowEndpoints.CleanupAsync);
            group.MapGet(DeveloperWorkflowEndpoints.RealtimeRoute, DeveloperWorkflowEndpoints.Realtime);
        }
    }
}
