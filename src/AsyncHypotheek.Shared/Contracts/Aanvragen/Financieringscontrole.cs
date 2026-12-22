namespace AsyncHypotheek.Shared.Contracts.Aanvragen;

public static class Financieringscontrole
{
    public static bool ProbeerBevestigen(Guid financieringId, Financieringsopzet? opzet, out Financieringsbeeld? beeld)
    {
        beeld = null;
        if (financieringId == Guid.Empty || opzet?.Leningdelen is not { Length: > 0 }
            || !Geldig(opzet.TotaalTeFinancieren))
            return false;

        var ids = new HashSet<Guid>();
        var delen = new List<Leningdeelbeeld>(opzet.Leningdelen.Length);
        var rest = opzet.TotaalTeFinancieren.Bedrag;
        foreach (var deel in opzet.Leningdelen)
        {
            if (deel is null || deel.LeningdeelId == Guid.Empty || !ids.Add(deel.LeningdeelId)
                || deel.Startdatum == default || deel.LooptijdInMaanden < 1
                || deel.RentevasteperiodeInMaanden < 1 || deel.RentevasteperiodeInMaanden > deel.LooptijdInMaanden
                || !Geldig(deel.Leenbedrag) || deel.Leenbedrag.Valuta != opzet.TotaalTeFinancieren.Valuta
                || deel.Leenbedrag.Bedrag > rest)
                return false;

            DateOnly einddatum;
            try { einddatum = deel.Startdatum.AddMonths(deel.LooptijdInMaanden); }
            catch (ArgumentOutOfRangeException) { return false; }

            rest -= deel.Leenbedrag.Bedrag;
            delen.Add(new(deel.LeningdeelId, financieringId, deel.Startdatum, einddatum,
                deel.LooptijdInMaanden, deel.RentevasteperiodeInMaanden, deel.Leenbedrag));
        }

        if (rest != 0)
            return false;

        beeld = new(financieringId, opzet.TotaalTeFinancieren, delen.ToArray());
        return true;
    }

    public static bool IsVolledig(Financieringsbeeld? beeld)
    {
        if (beeld?.Leningdelen is null || beeld.Leningdelen.Any(x => x is null))
            return false;

        var opzet = new Financieringsopzet(beeld.TotaalTeFinancieren, beeld.Leningdelen
            .Select(x => new LeningdeelInvoer(x.LeningdeelId, x.Startdatum, x.LooptijdInMaanden,
                x.RentevasteperiodeInMaanden, x.Leenbedrag)).ToArray());
        return ProbeerBevestigen(beeld.FinancieringId, opzet, out var verwacht)
            && verwacht!.Leningdelen.SequenceEqual(beeld.Leningdelen);
    }

    private static bool Geldig(Geldbedrag? geld)
        => geld is { Bedrag: > 0, Valuta: "EUR" or "USD" }
            && decimal.Round(geld.Bedrag, 2) == geld.Bedrag;
}
