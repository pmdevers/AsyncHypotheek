using System.Text.Json;
using AsyncHypotheek.Shared.Domain.ValueObjects;

namespace AsyncHypotheek.Shared.Tests.Domain.ValueObjects;

public class NonEmptyStringTests
{
    public class Create
    {
        [Test]
        [Arguments("a")]
        [Arguments("hello world")]
        [Arguments("  padded  ")]
        public async Task KeepsValueUnchanged(string value)
        {
            await Assert.That(NonEmptyString.Create(value).Value).IsEqualTo(value);
        }

        [Test]
        [Arguments("")]
        [Arguments(" ")]
        [Arguments("\t\n")]
        [Arguments(null)]
        public async Task RejectsEmptyOrWhitespace(string? value)
        {
            await Assert.That(() => NonEmptyString.Create(value!)).Throws<ArgumentNullException>();
        }
    }

    public class TryParse
    {
        [Test]
        [Arguments("abc", true)]
        [Arguments("", false)]
        [Arguments(null, false)]
        public async Task Validates(string? input, bool expected)
        {
            await Assert.That(NonEmptyString.TryParse(input, null, out _)).IsEqualTo(expected);
        }

        [Test]
        public async Task ReturnsParsedValue()
        {
            NonEmptyString.TryParse("abc", null, out var result);

            await Assert.That(result.Value).IsEqualTo("abc");
        }

        [Test]
        public async Task ReturnsFalseForWhitespaceWithoutThrowing()
        {
            // Whitespace is invalid for NonEmptyString, so TryParse must report failure instead of throwing.
            await Assert.That(NonEmptyString.TryParse("   ", null, out _)).IsFalse();
        }
    }

    public class Conversions
    {
        [Test]
        public async Task ConvertsImplicitlyToAndFromString()
        {
            NonEmptyString value = "abc";
            string back = value;

            await Assert.That(back).IsEqualTo("abc");
        }

        [Test]
        public async Task RejectsEmptyImplicitConversion()
        {
            await Assert.That(() => { NonEmptyString value = ""; return value; }).Throws<ArgumentNullException>();
        }
    }

    public class Equality
    {
        [Test]
        public async Task EqualsWhenValuesMatchCaseSensitively()
        {
            await Assert.That(NonEmptyString.Create("a")).IsEqualTo(NonEmptyString.Create("a"));
            await Assert.That(NonEmptyString.Create("a")).IsNotEqualTo(NonEmptyString.Create("A"));
        }
    }

    public class ToStringFormat
    {
        [Test]
        public async Task ReturnsValue()
        {
            await Assert.That(NonEmptyString.Create("abc").ToString()).IsEqualTo("abc");
        }
    }

    public class Json
    {
        [Test]
        public async Task RoundTripsAsString()
        {
            var json = JsonSerializer.Serialize(NonEmptyString.Create("abc"));

            await Assert.That(json).IsEqualTo("\"abc\"");
            await Assert.That(JsonSerializer.Deserialize<NonEmptyString>(json)).IsEqualTo(NonEmptyString.Create("abc"));
        }

        [Test]
        public async Task RejectsEmptyString()
        {
            await Assert.That(() => JsonSerializer.Deserialize<NonEmptyString>("\"\"")).Throws<JsonException>();
        }
    }
}
