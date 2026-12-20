using AsyncHypotheek.FinancieringsOpzet.Features.Leningdelen;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using MinimalKafka;

namespace AsyncHypotheek.FinancieringsOpzet.Tests;

public class LeningdelenRoutesTests
{
    [Test]
    public async Task MapsCreateReadAndRealtimeEndpoints()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddMinimalKafka();
        await using var app = builder.Build();
        app.MapLeningdelen();

        var routes = ((IEndpointRouteBuilder)app).DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .ToDictionary(endpoint => endpoint.RoutePattern.RawText!, endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single());

        await Assert.That(routes["/api/leningdelen/"]).IsEqualTo("POST");
        await Assert.That(routes["/api/leningdelen/{leningdeelId:guid}"]).IsEqualTo("GET");
        await Assert.That(routes["/api/leningdelen/{leningdeelId:guid}/realtime"]).IsEqualTo("GET");
    }
}
