using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class DossiernummerTests
{
    public class Format
    {
        [Test]
        [Arguments(2026, 0, 0L, "2026-1-000001")]
        [Arguments(2026, 2, 416L, "2026-3-000417")]
        [Arguments(2027, 5, 999998L, "2027-6-999999")]
        [Arguments(2027, 0, 1234566L, "2027-1-1234567")]
        public async Task GebruiktJaarPartitiePlusEenEnOffsetPlusEen(int jaar, int partitie, long offset, string verwacht)
            => await Assert.That(Dossiernummer.Create(new DateTimeOffset(jaar, 6, 1, 12, 0, 0, TimeSpan.Zero), partitie, offset).Value)
                .IsEqualTo(verwacht);

        [Test]
        [Arguments(-1, 0L)]
        [Arguments(0, -1L)]
        public async Task WeigertNegatieveKafkaPosities(int partitie, long offset)
            => await Assert.That(() => Dossiernummer.Create(DateTimeOffset.UnixEpoch, partitie, offset))
                .Throws<ArgumentOutOfRangeException>();
    }

    public class JaarVan
    {
        [Test]
        public async Task NieuwjaarsnachtInAmsterdamIsAlHetNieuweJaar()
            // 2026-12-31T23:30Z is 2027-01-01 00:30 in Amsterdam (UTC+1).
            => await Assert.That(Dossiernummer.Create(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero), 0, 0).Value)
                .IsEqualTo("2027-1-000001");

        [Test]
        public async Task LaatsteMinuutVanHetJaarInAmsterdamBlijftHetOudeJaar()
            => await Assert.That(Dossiernummer.Create(new DateTimeOffset(2026, 12, 31, 22, 59, 0, TimeSpan.Zero), 0, 0).Value)
                .IsEqualTo("2026-1-000001");

        [Test]
        public async Task ZomertijdWordtMeegenomen()
            => await Assert.That(Dossiernummer.Create(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero), 0, 0).Value)
                .IsEqualTo("2026-1-000001");
    }

    [Test]
    [Arguments(1L, "A-00000001")]
    [Arguments(100000000L, "A-100000000")]
    public async Task VanAanvraagvolgnummerBehoudtHetAanvragenformaat(long volgnummer, string verwacht)
        => await Assert.That(Dossiernummer.VanAanvraagvolgnummer(volgnummer).Value).IsEqualTo(verwacht);

    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    public async Task VanAanvraagvolgnummerVereistEenPositiefVolgnummer(long volgnummer)
        => await Assert.That(() => Dossiernummer.VanAanvraagvolgnummer(volgnummer))
            .Throws<ArgumentOutOfRangeException>();

    [Test]
    [Arguments("2026-3-000417")]
    [Arguments("2026-000123")]
    [Arguments("A-00000001")]
    [Arguments("")]
    public async Task ParseBehoudtUitgegevenNummers(string waarde)
        => await Assert.That(Dossiernummer.Parse(waarde).Value).IsEqualTo(waarde);

    [Test]
    public async Task TryParseWeigertNullZonderTeGooien()
        => await Assert.That(Dossiernummer.TryParse(null, null, out _)).IsFalse();
}
