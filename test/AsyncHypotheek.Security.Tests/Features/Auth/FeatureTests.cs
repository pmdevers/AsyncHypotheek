using AsyncHypotheek.Security.Configuration;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class FeatureTests
{
    [Test]
    public async Task MapsBeheerderUserCreationButNotDirectAdviseurCreationInDevelopment()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        builder.AddServiceConfigs(NullLogger.Instance);
        builder.Services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(nameof(FeatureTests)));
        await using var app = builder.Build();
        app.MapUsers();

        var postRoutes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Contains("POST") == true)
            .Select(e => e.RoutePattern.RawText!.TrimEnd('/'))
            .ToArray();

        await Assert.That(postRoutes.Contains("/auth/gebruikers")).IsTrue();
        await Assert.That(postRoutes.Contains("/development/adviseurs")).IsFalse();
        await Assert.That(postRoutes.Contains("/auth/development/adviseurs")).IsFalse();
    }

    [Test]
    public async Task MapsIdentityEndpointsWithRequiredMethods()
    {
        var builder = WebApplication.CreateBuilder();
        await using var app = builder.Build();
        app.MapAuth();

        var endpoints = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .ToDictionary(e => e.RoutePattern.RawText!, e => e);

        string Method(string route) => endpoints[route].Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single();

        await Assert.That(Method("/auth/login")).IsEqualTo("POST");
        await Assert.That(Method("/auth/logout")).IsEqualTo("POST");
        await Assert.That(Method("/auth/refresh")).IsEqualTo("POST");
        await Assert.That(Method("/auth/me")).IsEqualTo("GET");
        await Assert.That(Method("/.well-known/jwks.json")).IsEqualTo("GET");
        await Assert.That(Method("/auth/antiforgery/token")).IsEqualTo("GET");
    }
}
