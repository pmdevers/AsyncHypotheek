namespace AsyncHypotheek.Klant.Configuration;

public static class OptionConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddOptionConfigs(ILogger logger)
        {
            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}
