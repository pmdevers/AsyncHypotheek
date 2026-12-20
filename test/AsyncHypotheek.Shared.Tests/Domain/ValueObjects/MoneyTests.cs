using System.Text.Json;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class MoneyTests
{
    public class Parse
    {
        [Test]
        public async Task ParsesCurrencyAndAmount()
        {
            var money = Money.Parse("EUR 1000.00");

            await Assert.That(money.Currency).IsEqualTo(Currency.Euro);
            await Assert.That(money.Amount).IsEqualTo(Amount.Create(1000m));
        }

        [Test]
        public async Task AcceptsSymbolAndExtraSpaces()
        {
            var money = Money.Parse("  $   -2.5 ");

            await Assert.That(money).IsEqualTo(Money.Create(Currency.Dollar, Amount.Create(-2.5m)));
        }

        [Test]
        [Arguments("EUR")]
        [Arguments("1000")]
        [Arguments("EUR 1 2")]
        [Arguments("XXX 10")]
        [Arguments("EUR abc")]
        [Arguments("")]
        public async Task ThrowsFormatExceptionForInvalid(string input)
        {
            await Assert.That(() => Money.Parse(input)).Throws<FormatException>();
        }
    }

    public class TryParse
    {
        [Test]
        [Arguments("USD 5", true)]
        [Arguments("USD", false)]
        [Arguments("5 USD", false)]
        [Arguments("", false)]
        [Arguments(null, false)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(Money.TryParse(input, null, out _)).IsEqualTo(expected);
        }
    }

    public class Create
    {
        [Test]
        public async Task ResolvesCurrencyFromString()
        {
            var money = Money.Create("eur", 10m);

            await Assert.That(money.Currency).IsEqualTo(Currency.Euro);
            await Assert.That(money.Amount.Value).IsEqualTo(10m);
        }

        [Test]
        public async Task RejectsUnknownCurrencyCode()
        {
            await Assert.That(() => Money.Create("XXX", 1m)).Throws<FormatException>();
        }

        [Test]
        public async Task StringConstructorMatchesFactory()
        {
            await Assert.That(new Money("USD", 3m)).IsEqualTo(Money.Create("USD", 3m));
        }
    }

    public class Equality
    {
        [Test]
        public async Task EqualsWhenCurrencyAndAmountMatch()
        {
            await Assert.That(Money.Create("EUR", 5m)).IsEqualTo(Money.Create("EUR", 5m));
            await Assert.That(Money.Create("EUR", 5m)).IsNotEqualTo(Money.Create("USD", 5m));
            await Assert.That(Money.Create("EUR", 5m)).IsNotEqualTo(Money.Create("EUR", 6m));
        }
    }

    public class ToStringFormat
    {
        [Test]
        public async Task CombinesCodeAndAmount()
        {
            await Assert.That(Money.Create("EUR", 1000.5m).ToString()).IsEqualTo("EUR 1000.5");
        }

        [Test]
        public async Task RoundTripsThroughParse()
        {
            var money = Money.Create("USD", -12.25m);

            await Assert.That(Money.Parse(money.ToString())).IsEqualTo(money);
        }
    }

    public class Json
    {
        [Test]
        public async Task RoundTripsAsString()
        {
            var json = JsonSerializer.Serialize(Money.Create("EUR", 7m));

            await Assert.That(json).IsEqualTo("\"EUR 7\"");
            await Assert.That(JsonSerializer.Deserialize<Money>(json)).IsEqualTo(Money.Create("EUR", 7m));
        }
    }
}
