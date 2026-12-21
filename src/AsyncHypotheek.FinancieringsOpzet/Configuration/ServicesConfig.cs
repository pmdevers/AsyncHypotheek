using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Features.Channels;
using MinimalKafka;
using MinimalKafka.Serialization;

namespace AsyncHypotheek.FinancieringsOpzet.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs()
        {
            builder.Services.AddOpenApi();
            builder.Services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());
            builder.Services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);
            builder.Services.Configure<KafkaOptions>(options =>
            {
                var connectionString = builder.Configuration.GetConnectionString("kafka");
                if (!string.IsNullOrWhiteSpace(connectionString))
                {
                    options.Common["bootstrap.servers"] = connectionString;
                }
            });
            builder.Services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
                config.WithJsonSerializer(configureSerializer: options => options.Converters.Add(new ValueObjectJsonConverter()));
                config.WithClaimCheck();
            });

            var financieringAddress = builder.Configuration["FinancieringService:BaseAddress"]
                ?? throw new InvalidOperationException("FinancieringService:BaseAddress is not set in the configuration.");
            builder.Services.AddHttpClient("financiering", client => client.BaseAddress = new Uri(financieringAddress));

            return builder;
        }
    }
}
