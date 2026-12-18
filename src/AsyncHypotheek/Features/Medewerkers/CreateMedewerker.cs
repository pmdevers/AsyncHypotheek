using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.AspNetCore.Mvc;
using MinimalKafka.Producing;
using System.ComponentModel.DataAnnotations;

namespace AsyncHypotheek.Features.Medewerkers;

public static class CreateMedewerker
{
    public const string Route = "/";

    public record Request([Required] string Voornaam, [Required] string Achternaam, [Required] Email Email);

    public static async Task<IResult> HandleAsync(
        [FromServices] IKafkaProducer producer,
        [FromBody] Request request,
        CancellationToken cancellationToken)
    {
        var medewerkerId = MedewerkerId.New();
        var message = new MedewerkerCreated(request.Voornaam, request.Achternaam, request.Email);

        await producer.ProduceAsync(MedewerkerProjector.EventsTopic, medewerkerId, message, cancellationToken: cancellationToken);

        return Results.Accepted($"/medewerkers/{medewerkerId}", medewerkerId);
    }
}


