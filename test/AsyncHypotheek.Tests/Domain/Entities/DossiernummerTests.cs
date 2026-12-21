using AsyncHypotheek.Domain.Entities;

namespace AsyncHypotheek.Tests.Domain.Entities;

public class DossiernummerTests
{
    public class Format
    {
        [Test]
        [Arguments(2026, 1, "2026-000001")]
        [Arguments(2026, 123, "2026-000123")]
        [Arguments(2027, 999999, "2027-999999")]
        public async Task GebruiktJaarEnZesCijferigVolgnummer(int jaar, int volgnummer, string verwacht)
            => await Assert.That(Dossiernummer.Format(jaar, volgnummer)).IsEqualTo(verwacht);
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
