using AsyncHypotheek.Shared.Contracts.Gebruikers;
using MinimalKafka;

namespace AsyncHypotheek.Acceptant.Features.Profielen;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapProfielen()
        {
            app.MapTopic(GebruikerTopics.UserRollen, AcceptantProfielConsumer.HandleAsync);
            return app;
        }
    }
}
