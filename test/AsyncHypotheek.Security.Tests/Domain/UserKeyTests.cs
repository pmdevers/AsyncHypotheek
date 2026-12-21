using AsyncHypotheek.Security.Domain;

namespace AsyncHypotheek.Security.Tests.Domain;

public class UserKeyTests
{
    public class Create
    {
        [Test]
        public async Task NormalizesEmailToLowerCase()
        {
            var key = UserKey.Create(UserDomain.Adviseur, " Jane@Example.com ");
            await Assert.That(key.Email.Value).IsEqualTo("jane@example.com");
        }

        [Test]
        public async Task KeepsSameEmailInOtherDomainDistinct()
        {
            var adviseur = UserKey.Create(UserDomain.Adviseur, "jane@example.com");
            var klant = UserKey.Create(UserDomain.Klant, "jane@example.com");
            await Assert.That(adviseur).IsNotEqualTo(klant);
            await Assert.That(adviseur.ToString()).IsEqualTo("adviseur:jane@example.com");
        }
    }

    public class TryParse
    {
        [Test]
        public async Task RoundTripsToString()
        {
            var key = UserKey.Create(UserDomain.Klant, "jane@example.com");
            var parsed = UserKey.TryParse(key.ToString(), null, out var result);
            await Assert.That(parsed).IsTrue();
            await Assert.That(result).IsEqualTo(key);
        }

        [Test]
        [Arguments(null)]
        [Arguments("")]
        [Arguments("jane@example.com")]
        [Arguments("onbekend:jane@example.com")]
        [Arguments("adviseur:geen-email")]
        [Arguments("0:jane@example.com")]
        public async Task RejectsInvalidValue(string? value)
        {
            await Assert.That(UserKey.TryParse(value, null, out _)).IsFalse();
        }
    }
}
