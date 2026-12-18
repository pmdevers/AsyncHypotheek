using Microsoft.AspNetCore.Builder;
using Serilog;

namespace AsyncHypotheek.Security.Configuration;

public static class LoggerConfig
{
    public static WebApplicationBuilder AddLoggerConfigs(this WebApplicationBuilder builder)
    {
        // Add Serilog as an additional logging provider alongside OpenTelemetry
        // This allows both Serilog (for console/file) and OpenTelemetry (for Aspire) to work together

        builder.Logging.ClearProviders(); // Clear default providers to avoid duplicate logs

        builder.Logging.AddSerilog(new LoggerConfiguration()
          .ReadFrom.Configuration(builder.Configuration)
          .Enrich.FromLogContext()
          .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
          .WriteTo.Console()
          .CreateLogger());

        return builder;
    }
}
