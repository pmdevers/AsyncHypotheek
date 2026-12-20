using System.Globalization;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class PercentageTests
{
    public class Parse
    {
        [Test]
        [Arguments("5%", "0.05")]
        [Arguments("5", "0.05")]
        [Arguments("50‰", "0.05")]
        public async Task ParsesToRatio(string input, string ratio)
        {
            await Assert.That(Percentage.Parse(input).Value).IsEqualTo(decimal.Parse(ratio, CultureInfo.InvariantCulture));
        }
    }

    public class TryParse
    {
        [Test]
        public async Task RejectsGarbage()
        {
            await Assert.That(Percentage.TryParse("abc", out _)).IsFalse();
        }
    }
}
