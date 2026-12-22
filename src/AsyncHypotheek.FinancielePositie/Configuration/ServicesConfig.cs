using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.FinancielePositie.Features.Financieringen;
using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;
using Confluent.Kafka;
using MinimalKafka;
using MinimalKafka.Serialization;

namespace AsyncHypotheek.FinancielePositie.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs()
        {
            builder.Services.AddOpenApi();
            var aanvragenEnabled = builder.Configuration.GetValue<bool>("Aanvragen:Enabled");
            builder.Services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());
            builder.Services.Configure<HostOptions>(options => options.ServicesStartConcurrently = false);
            if (aanvragenEnabled)
            {
                builder.AddFinancieringen();
                builder.Services.AddHealthChecks()
                    .AddCheck<FinancielePositieDatabaseHealthCheck>("financielepositiedb",
                        tags: ["ready"], timeout: TimeSpan.FromSeconds(5));
            }

            builder.Services.Configure<KafkaOptions>(options =>
            {
                var connectionString = builder.Configuration.GetConnectionString("kafka");
                if (!string.IsNullOrWhiteSpace(connectionString))
                    options.Common["bootstrap.servers"] = connectionString;
            });
            builder.Services.AddMinimalKafka(config =>
            {
                config.WithConfiguration(builder.Configuration.GetSection("Kafka"));
                config.WithJsonSerializer(configureSerializer: options => options.Converters.Add(new ValueObjectJsonConverter()));
                if (aanvragenEnabled)
                {
                    config.WithGroupId("financiele-positie-aanvragen");
                    config.WithAutoOffsetReset(AutoOffsetReset.Earliest);
                }
                else
                {
                    config.WithClaimCheck();
                }
            });

            if (aanvragenEnabled)
            {
                builder.Services.PostConfigure<KafkaOptions>(options =>
                {
                    var durable = new ProducerConfig
                    {
                        EnableIdempotence = true,
                        Acks = Acks.All,
                        MessageTimeoutMs = 10_000,
                        EnableDeliveryReports = true
                    };
                    foreach (var (key, value) in durable)
                        options.Producer[key] = value;
                });
            }

            return builder;
        }
    }
}
