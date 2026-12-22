using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Developer.Features.Developer;
using AsyncHypotheek.Shared.Features.OpenApi;
using FileShare;
using MinimalKafka;
using MinimalKafka.Dashboard;
using MinimalKafka.Serialization;

namespace AsyncHypotheek.Developer.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs(ILogger logger)
        {
            builder.Services.AddOptions();
            builder.Services.AddSingleton(TimeProvider.System);
            if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
            {
                builder.Services.AddScoped<DeveloperWorkflowService>();
                builder.Services.AddHostedService<DeveloperWorkflowCleanupService>();
            }
            builder.Services.AddOpenApi(x => x.WithValueObjects());
            builder.Services.AddHealthChecks();
            builder.Services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());
            builder.Services.AddMinimalKafkaDashboard();
            builder.Services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
                config.WithJsonSerializer(configureSerializer: x =>
                    x.Converters.Add(new ValueObjectJsonConverter()));
                config.WithClaimCheck();
            });
            logger.ServicesRegistered("Configuration");
            return builder;
        }
    }
}
