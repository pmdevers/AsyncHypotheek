using AsyncHypotheek.Adviseur.Infrastructure.Auth;
using Microsoft.AspNetCore.Authentication;

namespace AsyncHypotheek.Adviseur.Features.Auth;

public static class Feature
{
    public const string RegiseurPolicy = "Regiseur";

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAuthFeature(IConfiguration configuration)
        {
            services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));
            services.AddHttpClient(JwksKeyProvider.HttpClientName);
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IJwksKeyProvider, JwksKeyProvider>();
            services.AddSingleton<AccessTokenValidator>();
            services.AddHttpContextAccessor();
            services.AddScoped<IRegiseurContext, HttpRegiseurContext>();

            services
                .AddAuthentication(AccessTokenAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, AccessTokenAuthenticationHandler>(
                    AccessTokenAuthenticationHandler.SchemeName, _ => { });

            services.AddAuthorizationBuilder()
                .AddPolicy(RegiseurPolicy, policy => policy
                    .AddAuthenticationSchemes(AccessTokenAuthenticationHandler.SchemeName)
                    .RequireAuthenticatedUser()
                    .RequireClaim(AuthClaims.Domain, AuthClaims.AdviseurDomain));

            return services;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>The <c>/api</c> group; every endpoint in it requires an authenticated Adviseur.</summary>
        public RouteGroupBuilder MapApi()
        {
            var api = app.MapGroup("api").RequireAuthorization(RegiseurPolicy);
            api.MapGet("me", GetMe.HandleAsync);
            return api;
        }
    }
}
