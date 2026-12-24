using System.Security.Cryptography;
using System.Text.Json;
using AsyncHypotheek.Aanvragen.Infrastructure.Storage;
using AsyncHypotheek.Shared.Contracts.Aanvragen;
using AsyncHypotheek.Shared.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Aanvragen.Features.Dossiers;

public sealed class DossierVerwerking(AanvragenTransacties transacties, TimeProvider klok)
{
    public Task VerwerkAsync(DossierVerzoek verzoek, CancellationToken ct)
    {
        // Compare the entire accepted command, including nested input, not the wire JSON formatting.
        var vingerafdruk = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(verzoek));
        return transacties.VoerUitAsync(async (db, token) =>
        {
            if (await db.Verzoeken.FindAsync([verzoek.VerzoekId], token) is { } verwerkt)
            {
                if (verwerkt.ActorId == verzoek.ActorId
                    && CryptographicOperations.FixedTimeEquals(verwerkt.Vingerafdruk, vingerafdruk)
                    && !await db.Outbox.AnyAsync(x => x.Topic == AanvraagTopics.Uitkomsten
                        && x.Sleutel == verzoek.VerzoekId && x.AfgeleverdOp == null, token))
                    LegUitkomstVast(db, verwerkt);

                return;
            }

            var dossier = await db.Dossiers.FindAsync([verzoek.DossierId], token);
            var bronnen = await LeesBronnenAsync(db, verzoek, dossier, token);
            var nummer = verzoek.Actie == DossierActie.Aanmaken && dossier is null && bronnen.ActorBekend
                && bronnen.Regisseur is not null && bronnen.Hypotheekgever is not null
                ? await VolgendNummerAsync(db, token) : null;
            var nu = klok.GetUtcNow();
            nu = nu.AddTicks(-(nu.Ticks % TimeSpan.TicksPerMicrosecond));
            var besluit = DossierBeslissingen.Beslis(verzoek, dossier?.Stand(), bronnen, nu,
                nummer, dossier?.IngediendOp);

            if (besluit.NieuweStand is { } stand)
                LegStandVast(db, dossier, stand, besluit.Indiening);
            if (besluit.Financieringsopdracht is { } opdracht)
                LegBerichtVast(db, AanvraagTopics.Financieringsverzoeken, opdracht.FinancieringId, opdracht);

            var nieuw = new VerwerktVerzoek
            {
                Id = verzoek.VerzoekId,
                ActorId = verzoek.ActorId,
                Vingerafdruk = vingerafdruk,
                UitkomstJson = JsonSerializer.Serialize(besluit.Uitkomst)
            };
            db.Verzoeken.Add(nieuw);
            LegUitkomstVast(db, nieuw);
        }, ct);
    }

    private static void LegUitkomstVast(AanvragenDbContext db, VerwerktVerzoek verzoek)
        => db.Outbox.Add(new() { Topic = AanvraagTopics.Uitkomsten, Sleutel = verzoek.Id, WaardeJson = verzoek.UitkomstJson });

    private static async Task<Dossierbronnen> LeesBronnenAsync(AanvragenDbContext db, DossierVerzoek verzoek,
        Dossier? dossier, CancellationToken ct)
    {
        var actor = await VindPersoonAsync(db, Persoonsoort.Medewerker, verzoek.ActorId, ct);
        if (actor is null || (verzoek.Actie != DossierActie.Aanmaken && dossier?.RegisseurId != actor.Id))
            return new(actor is not null);

        var regisseur = verzoek.Actie is DossierActie.Aanmaken or DossierActie.RegisseurWijzigen
            ? await VindPersoonAsync(db, Persoonsoort.Medewerker, verzoek.RegisseurId, ct) : actor;
        var hypotheekgever = verzoek.Actie switch
        {
            DossierActie.Aanmaken => await VindPersoonAsync(db, Persoonsoort.Hypotheekgever, verzoek.HypotheekgeverId, ct),
            DossierActie.OfferteAanvragen => await VindPersoonAsync(db, Persoonsoort.Hypotheekgever, dossier?.HypotheekgeverId, ct),
            _ => null
        };
        var financiering = verzoek.Actie is DossierActie.FinancieringKoppelen or DossierActie.OfferteAanvragen
            && verzoek.FinancieringId is { } id ? NaarBevestiging(await db.Financieringen.FindAsync([id], ct)) : null;
        var regisseurStand = regisseur is null ? null
            : new MedewerkerStand(regisseur.Id, regisseur.Voornaam, regisseur.Achternaam, regisseur.Email);
        var hypotheekgeverStand = hypotheekgever is null ? null
            : new HypotheekgeverStand(hypotheekgever.Id, hypotheekgever.Voornaam, hypotheekgever.Achternaam);
        return new(true, regisseurStand, hypotheekgeverStand, financiering, dossier?.IngediendeFinancieringId);
    }

    private static BevestigdeFinanciering? NaarBevestiging(Financieringsbron? bron)
    {
        if (bron is null)
            return null;
        var beeld = bron.BeeldJson is null ? null : JsonSerializer.Deserialize<Financieringsbeeld>(bron.BeeldJson);
        return new(bron.Schemaversie, bron.Bronversie, bron.DossierId, bron.Id, bron.Beschikbaar, beeld);
    }

    private static void LegStandVast(AanvragenDbContext db, Dossier? dossier, DossierStand stand, DossierbeeldBijIndiening? beeld)
    {
        if (dossier is null)
        {
            dossier = new() { Id = stand.Id, Dossiernummer = stand.Dossiernummer,
                AangemaaktOp = stand.AangemaaktOp, HypotheekgeverId = stand.HypotheekgeverId };
            db.Dossiers.Add(dossier);
        }

        dossier.RegisseurId = stand.RegiseurId;
        dossier.Financieringen = stand.Financieringen;
        dossier.OfferteAangevraagdDoor = stand.OfferteAangevraagdDoor;
        if (beeld is not null)
        {
            dossier.IngediendOp = beeld.IngediendOp;
            dossier.IngediendeFinancieringId = beeld.Financiering.FinancieringId;
            LegBerichtVast(db, AanvraagTopics.Aanvragen, beeld.DossierId, beeld);
        }

        LegBerichtVast(db, AanvraagTopics.Dossiers, stand.Id, stand);
    }

    private static async Task<string> VolgendNummerAsync(AanvragenDbContext db, CancellationToken ct)
    {
        var nummer = await db.Database.SqlQueryRaw<long>("SELECT nextval('dossiernummer') AS \"Value\"").SingleAsync(ct);
        return Dossiernummer.VanAanvraagvolgnummer(nummer).Value;
    }

    private static Task<Persoon?> VindPersoonAsync(AanvragenDbContext db, Persoonsoort soort, Guid? id, CancellationToken ct)
        => id is null ? Task.FromResult<Persoon?>(null)
            : db.Personen.FirstOrDefaultAsync(x => x.Soort == soort && x.Id == id && !x.Verwijderd, ct);

    private static void LegBerichtVast<T>(AanvragenDbContext db, string topic, Guid sleutel, T waarde)
        => db.Outbox.Add(new() { Topic = topic, Sleutel = sleutel, WaardeJson = JsonSerializer.Serialize(waarde) });
}
