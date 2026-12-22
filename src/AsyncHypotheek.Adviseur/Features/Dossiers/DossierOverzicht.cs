namespace AsyncHypotheek.Adviseur.Features.Dossiers;

/// <summary>Derived Dossierstatus (decision ticket #15); never stored by the Dossier service.</summary>
public enum DossierStatus
{
    Open = 0,
    OfferteAangevraagd = 1,
}

/// <summary>
/// One row of the Adviseur Dossier read model. Names are denormalised at write time
/// (no joins at read time); a Dossier that arrives before its names has empty names until they arrive.
/// </summary>
public class DossierOverzicht
{
    public Guid Id { get; set; }
    public string Dossiernummer { get; set; } = "";
    public DateTimeOffset AangemaaktOp { get; set; }
    public DossierStatus Status { get; set; }
    public Guid RegiseurId { get; set; }
    public string RegiseurNaam { get; set; } = "";
    public Guid? HypotheekgeverId { get; set; }
    public string HypotheekgeverNaam { get; set; } = "";
    public string HypotheekgeverAchternaam { get; set; } = "";
    public int AantalFinancieringen { get; set; }

    /// <summary>Bumped on every write of the row; lets realtime clients drop stale events (last wins).</summary>
    public long Versie { get; set; }
}

/// <summary>Latest known name of a Medewerker (from the <c>medewerkers</c> topic), used to denormalise the Regiseur name.</summary>
public class MedewerkerNaam
{
    public Guid Id { get; set; }
    public string Naam { get; set; } = "";
}

/// <summary>Latest known name of a Hypotheekgever (from the <c>hypotheekgevers</c> topic).</summary>
public class HypotheekgeverNaam
{
    public Guid Id { get; set; }
    public string Naam { get; set; } = "";
    public string Achternaam { get; set; } = "";
}
