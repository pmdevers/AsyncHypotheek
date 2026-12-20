using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class EmailTests
{
    public class TryParse
    {
        [Test]
        [Arguments("jane@example.com", true)]
        [Arguments("not-an-email", false)]
        [Arguments("", false)]
        [Arguments(null, false)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(Email.TryParse(input, null, out _)).IsEqualTo(expected);
        }
    }

    public class Create
    {
        [Test]
        public async Task RejectsInvalidValue()
        {
            await Assert.That(() => Email.Create("nope")).Throws<ArgumentException>();
        }
    }
}
