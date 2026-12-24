using AsyncHypotheek.Domain.Abstractions;
using AsyncHypotheek.Features.Channels;
using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Infrastructure.Tokens;
using AsyncHypotheek.Shared.Features.OpenApi;
using Microsoft.AspNetCore.Identity;
using MinimalKafka;
using MinimalKafka.Dashboard;
using MinimalKafka.Serialization;

namespace AsyncHypotheek.Security.Configuration;

public static class ServiceConfigs
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddServiceConfigs(ILogger logger)
        {
            var services = builder.Services;

            var authSection = builder.Configuration.GetSection(AuthOptions.SectionName);
            services.Configure<AuthOptions>(authSection);
            var authOptions = authSection.Get<AuthOptions>() ?? new AuthOptions();
            services.AddAntiforgery(x => x.HeaderName = authOptions.AntiforgeryHeaderName);
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
            services.AddSingleton<LoginRateLimiter>();
            services.AddScoped<SigningKeyRing>();
            services.AddScoped<SessionService>();
            services.AddScoped<PasswordTokenService>();
            services.AddTransient<RequireAntiforgery>();
            services.AddTransient<RequireBeheerder>();
            services.Configure<HoofdbeheerderOptions>(builder.Configuration.GetSection(HoofdbeheerderOptions.SectionName));
            services.AddHostedService<HoofdbeheerderSynchronizer>();
            services.AddOptions();
            services.AddOpenApi(x =>
            {
                x.WithValueObjects();
            });
            services.AddHealthChecks();

            services.AddEventChannels(builder.Configuration, new ValueObjectJsonConverter());

            services.AddMinimalKafkaDashboard();
            services.AddMinimalKafka(config =>
            {
                config.WithJsonSerializer(configureSerializer: x =>
                {
                    x.Converters.Add(new ValueObjectJsonConverter());
                });
                config.WithClaimCheck();
            });

            if (builder.Environment.IsDevelopment())
            {
                services.Configure<AdviseurSeedOptions>(
                    builder.Configuration.GetSection(AdviseurSeedOptions.SectionName));
                services.AddHostedService<DevelopmentAdviseurPasswordSynchronizer>();
            }

            logger.ServicesRegistered("Configuration");

            return builder;
        }
    }
}
