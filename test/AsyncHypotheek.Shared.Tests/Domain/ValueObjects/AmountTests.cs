using System.Globalization;
using System.Text.Json;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class AmountTests
{
    public class Parse
    {
        [Test]
        [Arguments("1000.00", "1000.00")]
        [Arguments("-5.5", "-5.5")]
        [Arguments("0", "0")]
        [Arguments("1,000.50", "1000.50")]
        public async Task ParsesInvariantDecimal(string input, string expected)
        {
            await Assert.That(Amount.Parse(input).Value).IsEqualTo(decimal.Parse(expected, CultureInfo.InvariantCulture));
        }

        [Test]
        public async Task UsesSuppliedFormatProvider()
        {
            var result = Amount.Parse("1,5", CultureInfo.GetCultureInfo("nl-NL"));

            await Assert.That(result.Value).IsEqualTo(1.5m);
        }

        [Test]
        [Arguments("abc")]
        [Arguments("")]
        [Arguments("1.2.3")]
        public async Task ThrowsFormatExceptionForInvalidInput(string input)
        {
            await Assert.That(() => Amount.Parse(input)).Throws<FormatException>();
        }
    }

    public class TryParse
    {
        [Test]
        [Arguments("12.34", true)]
        [Arguments("abc", false)]
        [Arguments("", false)]
        [Arguments(null, false)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(Amount.TryParse(input, null, out _)).IsEqualTo(expected);
        }
    }

    public class Arithmetic
    {
        [Test]
        public async Task AddsAndSubtracts()
        {
            await Assert.That((Amount.Create(10) + Amount.Create(2.5m)).Value).IsEqualTo(12.5m);
            await Assert.That((Amount.Create(10) - Amount.Create(12)).Value).IsEqualTo(-2m);
        }

        [Test]
        public async Task MultipliesAndDividesByDecimal()
        {
            await Assert.That((Amount.Create(10) * 3m).Value).IsEqualTo(30m);
            await Assert.That((Amount.Create(10) / 4m).Value).IsEqualTo(2.5m);
        }

        [Test]
        public async Task MultipliesAndDividesByPercentage()
        {
            await Assert.That((Amount.Create(200) * Percentage.Parse("5%")).Value).IsEqualTo(10m);
            await Assert.That((Amount.Create(10) / Percentage.Parse("50%")).Value).IsEqualTo(20m);
        }

        [Test]
        public async Task ThrowsWhenDividingByZero()
        {
            await Assert.That(() => Amount.Create(1) / 0m).Throws<DivideByZeroException>();
        }

        [Test]
        public async Task ThrowsOnOverflow()
        {
            await Assert.That(() => Amount.Max + Amount.One).Throws<OverflowException>();
        }
    }

    public class Conversions
    {
        [Test]
        public async Task ConvertsImplicitlyFromDecimalAndExplicitlyBack()
        {
            Amount amount = 7.5m;

            await Assert.That((decimal)amount).IsEqualTo(7.5m);
        }
    }

    public class Equality
    {
        [Test]
        public async Task EqualsWhenValuesMatch()
        {
            await Assert.That(Amount.Create(5)).IsEqualTo(Amount.Create(5));
            await Assert.That(Amount.Create(5)).IsNotEqualTo(Amount.Create(6));
        }

        [Test]
        public async Task ExposesWellKnownValues()
        {
            await Assert.That(Amount.Zero.Value).IsEqualTo(0m);
            await Assert.That(Amount.One.Value).IsEqualTo(1m);
            await Assert.That(Amount.Max.Value).IsEqualTo(decimal.MaxValue);
            await Assert.That(Amount.Min.Value).IsEqualTo(decimal.MinValue);
        }
    }

    public class ToStringFormat
    {
        [Test]
        public async Task UsesInvariantCulture()
        {
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("nl-NL");
                await Assert.That(Amount.Create(1.5m).ToString()).IsEqualTo("1.5");
            }
            finally
            {
                CultureInfo.CurrentCulture = previous;
            }
        }
    }

    public class Json
    {
        [Test]
        public async Task RoundTripsAsString()
        {
            var json = JsonSerializer.Serialize(Amount.Create(12.5m));
            var back = JsonSerializer.Deserialize<Amount>(json);

            await Assert.That(json).IsEqualTo("\"12.5\"");
            await Assert.That(back).IsEqualTo(Amount.Create(12.5m));
        }

        [Test]
        public async Task ReadsJsonNumber()
        {
            await Assert.That(JsonSerializer.Deserialize<Amount>("42.5")).IsEqualTo(Amount.Create(42.5m));
        }

        [Test]
        public async Task RejectsInvalidString()
        {
            await Assert.That(() => JsonSerializer.Deserialize<Amount>("\"abc\"")).Throws<JsonException>();
        }
    }
}
