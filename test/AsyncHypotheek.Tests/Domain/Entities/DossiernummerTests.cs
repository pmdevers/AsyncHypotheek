using AsyncHypotheek.Domain.Entities;

namespace AsyncHypotheek.Tests.Domain.Entities;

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
            => await Assert.That(Dossiernummer.Format(jaar, partitie, offset)).IsEqualTo(verwacht);
    }

    public class JaarVan
    {
        [Test]
        public async Task NieuwjaarsnachtInAmsterdamIsAlHetNieuweJaar()
            // 2026-12-31T23:30Z is 2027-01-01 00:30 in Amsterdam (UTC+1).
            => await Assert.That(Dossiernummer.JaarVan(new DateTimeOffset(2026, 12, 31, 23, 30, 0, TimeSpan.Zero))).IsEqualTo(2027);

        [Test]
        public async Task LaatsteMinuutVanHetJaarInAmsterdamBlijftHetOudeJaar()
            => await Assert.That(Dossiernummer.JaarVan(new DateTimeOffset(2026, 12, 31, 22, 59, 0, TimeSpan.Zero))).IsEqualTo(2026);

        [Test]
        public async Task ZomertijdWordtMeegenomen()
            => await Assert.That(Dossiernummer.JaarVan(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero))).IsEqualTo(2026);
    }
}
