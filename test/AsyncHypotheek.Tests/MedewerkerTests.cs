using AsyncHypotheek.Domain.Entities;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Tests;

public class MedewerkerTests
{
    [Test]
    public async Task MedewerkerKeepsAssignedValues()
    {
        var medewerker = new Medewerker
        {
            Voornaam = "Jane",
            Achternaam = "Doe",
            Email = Email.Create("jane@example.com")
        };
        await Assert.That(medewerker.Email.Value).IsEqualTo("jane@example.com");
    }
}
