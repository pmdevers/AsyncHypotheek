using AsyncHypotheek.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Tests.Infrastructure.Storage;

public class DossierConfigurationTests
{
    [Test]
    public async Task DossiernummerValueObjectWijzigtHetDatabaseschemaNiet()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql().Options;
        using var db = new AppDbContext(options);

        await Assert.That(db.Database.HasPendingModelChanges()).IsFalse();
    }
}
