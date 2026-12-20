using System.Text.Json;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class CurrencyTests
{
    public class Parse
    {
        [Test]
        [Arguments("EUR", "EUR")]
        [Arguments("eur", "EUR")]
        [Arguments(" Eur ", "EUR")]
        [Arguments("€", "EUR")]
        [Arguments("USD", "USD")]
        [Arguments("usd", "USD")]
        [Arguments("$", "USD")]
        public async Task ResolvesKnownCurrency(string input, string code)
        {
            await Assert.That(Currency.Parse(input).Code).IsEqualTo(code);
        }

        [Test]
        [Arguments("XXX")]
        [Arguments("")]
        [Arguments("  ")]
        public async Task ThrowsFormatExceptionForUnsupported(string input)
        {
            await Assert.That(() => Currency.Parse(input)).Throws<FormatException>();
        }
    }

    public class TryParse
    {
        [Test]
        [Arguments("EUR", true)]
        [Arguments("GBP", false)]
        [Arguments("", false)]
        [Arguments(null, false)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(Currency.TryParse(input, null, out _)).IsEqualTo(expected);
        }
    }

    public class Create
    {
        [Test]
        public async Task KeepsProvidedParts()
        {
            var currency = Currency.Create("£", "GBP", "Pound");

            await Assert.That(currency.Symbol).IsEqualTo("£");
            await Assert.That(currency.Code).IsEqualTo("GBP");
            await Assert.That(currency.Name).IsEqualTo("Pound");
        }

        [Test]
        [Arguments("", "GBP", "Pound")]
        [Arguments(" ", "GBP", "Pound")]
        [Arguments("£", "", "Pound")]
        [Arguments("£", "GBP", "")]
        [Arguments("£", "GBP", null)]
        public async Task RejectsEmptyParts(string symbol, string code, string? name)
        {
            await Assert.That(() => Currency.Create(symbol, code, name!)).Throws<ArgumentException>();
        }
    }

    public class WellKnownValues
    {
        [Test]
        public async Task ExposesEuroAndDollar()
        {
            await Assert.That(Currency.Euro.Code).IsEqualTo("EUR");
            await Assert.That(Currency.Euro.Symbol).IsEqualTo("€");
            await Assert.That(Currency.Dollar.Code).IsEqualTo("USD");
            await Assert.That(Currency.Dollar.Symbol).IsEqualTo("$");
        }
    }

    public class Equality
    {
        [Test]
        public async Task EqualsWhenAllPartsMatch()
        {
            await Assert.That(Currency.Parse("€")).IsEqualTo(Currency.Euro);
            await Assert.That(Currency.Euro).IsNotEqualTo(Currency.Dollar);
        }
    }

    public class ToStringFormat
    {
        [Test]
        public async Task ReturnsCode()
        {
            await Assert.That(Currency.Euro.ToString()).IsEqualTo("EUR");
        }
    }

    public class Json
    {
        [Test]
        public async Task RoundTripsViaCode()
        {
            var json = JsonSerializer.Serialize(Currency.Dollar);

            await Assert.That(json).IsEqualTo("\"USD\"");
            await Assert.That(JsonSerializer.Deserialize<Currency>(json)).IsEqualTo(Currency.Dollar);
        }
    }
}
