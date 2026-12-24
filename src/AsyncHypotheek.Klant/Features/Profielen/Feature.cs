using AsyncHypotheek.Shared.Contracts.Gebruikers;
using MinimalKafka;

namespace AsyncHypotheek.Klant.Features.Profielen;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapProfielen()
        {
            app.MapTopic(GebruikerTopics.UserRollen, KlantProfielConsumer.HandleAsync);
            return app;
        }
    }
}
