namespace AsyncHypotheek.Adviseur.Features.Auth;

public static class GetMe
{
    public sealed record Response(Guid MedewerkerId);

    public static IResult HandleAsync(IRegiseurContext regiseur)
        => TypedResults.Ok(new Response(regiseur.MedewerkerId));
}
