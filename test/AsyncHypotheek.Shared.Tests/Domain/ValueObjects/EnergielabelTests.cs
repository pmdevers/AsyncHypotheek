using System.Text.Json;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class EnergielabelTests
{
    public class Parse
    {
        [Test]
        [Arguments("A++++")]
        [Arguments("A+++")]
        [Arguments("A++")]
        [Arguments("A+")]
        [Arguments("A")]
        [Arguments("B")]
        [Arguments("C")]
        [Arguments("D")]
        [Arguments("E")]
        [Arguments("F")]
        [Arguments("?")]
        [Arguments("")]
        public async Task ParsesAllValidLabels(string input)
        {
            await Assert.That(Energielabel.Parse(input).Label).IsEqualTo(input);
        }

        [Test]
        [Arguments("G")]
        [Arguments("a")]
        [Arguments("A+++++")]
        [Arguments(" A")]
        public async Task ThrowsFormatExceptionForInvalid(string input)
        {
            await Assert.That(() => Energielabel.Parse(input)).Throws<FormatException>();
        }
    }

    public class TryParse
    {
        [Test]
        [Arguments("B", true)]
        [Arguments("G", false)]
        [Arguments("b", false)]
        [Arguments("", true)]
        [Arguments(null, true)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(Energielabel.TryParse(input, null, out _)).IsEqualTo(expected);
        }

        [Test]
        public async Task MapsNullToEmptyLabel()
        {
            Energielabel.TryParse(null, null, out var result);

            await Assert.That(result).IsEqualTo(Energielabel.Empty);
        }
    }

    public class Constructor
    {
        [Test]
        [Arguments("G")]
        [Arguments("a")]
        [Arguments("A+++++")]
        public async Task RejectsInvalidLabel(string label)
        {
            await Assert.That(() => new Energielabel(label)).Throws<ArgumentException>();
        }
    }

    public class Equality
    {
        [Test]
        public async Task EqualsWhenLabelMatches()
        {
            await Assert.That(Energielabel.Parse("A+")).IsEqualTo(Energielabel.A1);
            await Assert.That(Energielabel.A).IsNotEqualTo(Energielabel.B);
        }

        [Test]
        public async Task ExposesWellKnownLabels()
        {
            await Assert.That(Energielabel.A4.Label).IsEqualTo("A++++");
            await Assert.That(Energielabel.Unknown.Label).IsEqualTo("?");
            await Assert.That(Energielabel.Empty.Label).IsEqualTo(string.Empty);
        }
    }

    public class ToStringFormat
    {
        [Test]
        public async Task ReturnsLabel()
        {
            await Assert.That(Energielabel.A2.ToString()).IsEqualTo("A++");
        }
    }

    public class Json
    {
        [Test]
        public async Task RoundTripsAsString()
        {
            var json = JsonSerializer.Serialize(Energielabel.A3);

            await Assert.That(JsonDocument.Parse(json).RootElement.GetString()).IsEqualTo("A+++");
            await Assert.That(JsonSerializer.Deserialize<Energielabel>(json)).IsEqualTo(Energielabel.A3);
        }

        [Test]
        public async Task RejectsInvalidLabel()
        {
            await Assert.That(() => JsonSerializer.Deserialize<Energielabel>("\"Z\"")).Throws<JsonException>();
        }
    }
}
