namespace AsyncHypotheek.Features.Financiering;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapFinanciering()
        {
            var group = app.MapGroup("/api/financiering")
                .WithTags("Financiering");

            //app.MapTopic(Consumer.Topic, Consumer.Handle);
            //app.MapProjector<FinancieringProjector>(x =>
            //{
            //    x.ErrorTopic = "financiering-errors";
            //    x.EventsTopic = "financiering-events";
            //    x.StateTopic = "financiering";
            //});
            //group.MapGet(Realtime.Route, Realtime.Handle);
            //group.MapGet(GetFinanciering.Route, GetFinanciering.HandleAsync);
            //group.MapPost(CreateFinanciering.Route, CreateFinanciering.HandleAsync);
            //group.MapPost(AddLeningdeel.Route, AddLeningdeel.HandleAsync);
            return app;
        }
    }
}
