using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Infrastructure.Storage;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Security.Features.Users;

/// <summary>Beheerder-only: lists and searches Gebruikers by email or name.</summary>
public static class ListGebruikers
{
    public const string Route = "/";
    public const int MaxTake = 100;

    public sealed record Response(GebruikerBeheer.GebruikerResponse[] Items, int Total);

    public static async Task<IResult> HandleAsync(
        [FromServices] AppDbContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? zoek = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 25)
    {
        if (skip < 0 || take is < 1 or > MaxTake)
            return GebruikerBeheer.InvalidInput($"skip moet >= 0 zijn en take tussen 1 en {MaxTake}.");

        // The key is stored through a value converter, so the filter runs on the loaded rows.
        var users = await context.Users.AsNoTracking().ToListAsync(cancellationToken);
        var term = zoek?.Trim();
        var matches = users
            .Where(x => string.IsNullOrEmpty(term)
                || x.UserId.Email.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                || x.Name.Value.Contains(term, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.UserId.Email.Value, StringComparer.Ordinal)
            .ToList();

        return TypedResults.Ok(new Response(
            [.. matches.Skip(skip).Take(take).Select(GebruikerBeheer.ToResponse)], matches.Count));
    }
}
