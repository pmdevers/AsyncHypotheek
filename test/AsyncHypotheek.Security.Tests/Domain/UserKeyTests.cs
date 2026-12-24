using AsyncHypotheek.Security.Domain;

namespace AsyncHypotheek.Security.Tests.Domain;

public class UserKeyTests
{
    public class Create
    {
        [Test]
        public async Task NormalizesEmailToLowerCase()
        {
            var key = UserKey.Create(" Jane@Example.com ");
            await Assert.That(key.Email.Value).IsEqualTo("jane@example.com");
        }

        [Test]
        public async Task SameEmailInDifferentCaseIsTheSameKey()
        {
            await Assert.That(UserKey.Create("JANE@example.com")).IsEqualTo(UserKey.Create("jane@example.com"));
            await Assert.That(UserKey.Create("jane@example.com").ToString()).IsEqualTo("jane@example.com");
        }
    }

    public class TryParse
    {
        [Test]
        public async Task RoundTripsToString()
        {
            var key = UserKey.Create("jane@example.com");
            var parsed = UserKey.TryParse(key.ToString(), null, out var result);
            await Assert.That(parsed).IsTrue();
            await Assert.That(result).IsEqualTo(key);
        }

        [Test]
        [Arguments(null)]
        [Arguments("")]
        [Arguments("geen-email")]
        [Arguments("adviseur:jane@example.com")]
        public async Task RejectsInvalidValue(string? value)
        {
            await Assert.That(UserKey.TryParse(value, null, out _)).IsFalse();
        }
    }
}
