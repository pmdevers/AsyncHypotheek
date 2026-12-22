namespace AsyncHypotheek.Aanvragen.Features.Dossiers;

internal static class Feature
{
    public static void AddDossiers(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton<DossierVerwerking>();
        builder.Services.AddSingleton<Bronprojecties>();
    }

    public static void MapDossiers(this WebApplication app) => DossierTopics.Map(app);
}
