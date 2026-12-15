using AsyncHypotheek.Configuration;
using MinimalKafka;
using MinimalKafka.Stream.Aggregate;

namespace AsyncHypotheek.Features.Documents;

public static class Feature
{
    extension(WebApplication app)
    {

        public void MapDocuments()
        {
            var group = app.MapGroup("/documents")
                .WithTags("Documents");

            app.MapTopic(Consumer.Topic, Consumer.Handle);
            app.MapProjector<DocumentProjector>(x =>
            {
                x.EventsTopic = DocumentProjector.EventsTopic;
                x.StateTopic = DocumentProjector.StateTopic;
                x.ErrorTopic = DocumentProjector.ErrorsTopic;
            });

            group.MapGet(Realtime.Route, Realtime.Handle);
            group.MapGet(GetDocument.Route, GetDocument.HandleAsync);

            var upload = group.MapPost(UploadDocument.Route, UploadDocument.HandleAsync);

            // The Scalar/OpenAPI UI cannot supply an antiforgery token, so only skip validation where it is exposed.
            if (app.Environment.IsDevelopment() || app.Environment.IsTesting())
            {
                upload.DisableAntiforgery();
            }
        }
    }
}
