using AsyncHypotheek.Security.Features.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class FeatureTests
{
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
