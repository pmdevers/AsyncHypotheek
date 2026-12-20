using System.Globalization;
using System.Text.Json;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class MonthsTests
{
    public class TryParse
    {
        [Test]
        [Arguments("0", true)]
        [Arguments("12", true)]
        [Arguments("360", true)]
        [Arguments("-1", false)]
        [Arguments("1.5", false)]
        [Arguments("abc", false)]
        [Arguments("", false)]
        [Arguments(null, false)]
        [Arguments("2147483648", false)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(Months.TryParse(input, null, out _)).IsEqualTo(expected);
        }

        [Test]
        public async Task ReturnsParsedValue()
        {
            Months.TryParse("24", CultureInfo.InvariantCulture, out var result);

            await Assert.That(result.Value).IsEqualTo(24);
        }
    }

    public class Create
    {
        [Test]
        [Arguments(0)]
        [Arguments(360)]
        [Arguments(int.MaxValue)]
        public async Task AcceptsNonNegative(int value)
        {
            await Assert.That(Months.Create(value).Value).IsEqualTo(value);
        }

        [Test]
        [Arguments(-1)]
        [Arguments(int.MinValue)]
        public async Task RejectsNegative(int value)
        {
            await Assert.That(() => Months.Create(value)).Throws<ArgumentOutOfRangeException>();
        }
    }

    public class Conversions
    {
        [Test]
        public async Task ConvertsImplicitlyToAndFromInt()
        {
            Months months = 18;
            int back = months;

            await Assert.That(back).IsEqualTo(18);
        }

        [Test]
        public async Task RejectsNegativeImplicitConversion()
        {
            await Assert.That(() => { Months months = -3; return months; }).Throws<ArgumentOutOfRangeException>();
        }
    }

    public class Equality
    {
        [Test]
        public async Task EqualsWhenValuesMatch()
        {
            await Assert.That(Months.Create(12)).IsEqualTo(Months.Create(12));
            await Assert.That(Months.Create(12)).IsNotEqualTo(Months.Create(13));
        }
    }

    public class ToStringFormat
    {
        [Test]
        public async Task ReturnsInvariantNumber()
        {
            await Assert.That(Months.Create(360).ToString()).IsEqualTo("360");
        }
    }

    public class Json
    {
        [Test]
        public async Task RoundTripsAsString()
        {
            var json = JsonSerializer.Serialize(Months.Create(12));

            await Assert.That(json).IsEqualTo("\"12\"");
            await Assert.That(JsonSerializer.Deserialize<Months>(json)).IsEqualTo(Months.Create(12));
        }

        [Test]
        public async Task ReadsJsonNumber()
        {
            await Assert.That(JsonSerializer.Deserialize<Months>("24")).IsEqualTo(Months.Create(24));
        }

        [Test]
        public async Task RejectsNegativeValue()
        {
            await Assert.That(() => JsonSerializer.Deserialize<Months>("-1")).Throws<JsonException>();
        }
    }
}
