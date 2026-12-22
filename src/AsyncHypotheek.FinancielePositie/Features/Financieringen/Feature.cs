using AsyncHypotheek.FinancielePositie.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using Microsoft.EntityFrameworkCore;
using MinimalKafka;
using MinimalKafka.Middleware.Resilience;
using Npgsql;

namespace AsyncHypotheek.FinancielePositie.Features.Financieringen;

public static class Feature
{
    public static WebApplicationBuilder AddFinancieringen(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("financielepositiedb");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:financielepositiedb is required when Aanvragen is enabled.");
        if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("kafka")))
            throw new InvalidOperationException("ConnectionStrings:kafka is required when Aanvragen is enabled.");

        var authenticatie = new AanvraagBerichtAuthenticatie(builder.Configuration);
        authenticatie.VereisSleutel(AanvraagBerichtAuthenticatie.FinanceKey);
        builder.Services.AddSingleton(authenticatie);
        builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        builder.Services.AddHostedService<AppDbContextInitializationService>();
        builder.Services.AddHostedService<BevestigingenPubliceren>();
        builder.Services.AddScoped<Consumer>();
        return builder;
    }

    public static WebApplication MapFinancieringen(this WebApplication app)
    {
        app.MapTopic(AanvraagTopics.Financieringsverzoeken,
                (KafkaContext bericht) => bericht.RequestServices.GetRequiredService<Consumer>().HandleAsync(bericht))
            .WithRetry(options =>
            {
                options.MaxAttempts = 3;
                options.ShouldRetry = exception => exception is NpgsqlException { IsTransient: true };
            });
        return app;
    }
}
