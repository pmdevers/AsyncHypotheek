using AsyncHypotheek.Adviseur.Domain.Abstractions;
using AsyncHypotheek.Adviseur.Infrastructure.Storage;
using FileShare;

namespace AsyncHypotheek.Adviseur.Infrastructure;

public static class InfastructureExtensions
{
    extension(WebApplicationBuilder builder)
    {
        public WebApplicationBuilder AddInfrastructure(ILogger logger)
        {
            var redisConnectionString = builder.Configuration.GetConnectionString("Redis");
            if (string.IsNullOrWhiteSpace(redisConnectionString))
            {
                throw new InvalidOperationException("Connection string 'Redis' must be configured.");
            }

            var adviseurDb = builder.Configuration.GetConnectionString(AdviseurDbContextExtensions.ConnectionName);
            if (string.IsNullOrWhiteSpace(adviseurDb))
            {
                throw new InvalidOperationException("Connection string 'adviseurdb' must be configured.");
            }

            builder.Services.AddAdviseurDbContext(adviseurDb);

            builder.Services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnectionString;
                options.InstanceName = "AsyncHypotheek.Adviseur:";
            });
            builder.Services.AddScoped<IUnitOfWork, RedisUnitOfWork>();

            logger.ServicesRegistered("Infrastructure");

            return builder;
        }
    }
}
