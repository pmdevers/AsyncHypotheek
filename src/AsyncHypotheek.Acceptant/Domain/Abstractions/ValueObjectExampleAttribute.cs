using System.Globalization;
using System.Reflection;

namespace AsyncHypotheek.Acceptant.Domain.Abstractions;

[AttributeUsage(AttributeTargets.Struct | AttributeTargets.Class, Inherited = false)]
public sealed class ValueObjectExampleAttribute : Attribute
{
    private readonly string? _value;
    private readonly Type? _generatorType;
    private readonly string? _generatorMember;

    public ValueObjectExampleAttribute(string value)
    {
        _value = value;
    }

    /// <summary>
    /// Generates the example by invoking a public static parameterless method or reading a public static property,
    /// for example <c>[ValueObjectExample(typeof(Guid), nameof(Guid.NewGuid))]</c>.
    /// </summary>
    public ValueObjectExampleAttribute(Type generatorType, string memberName)
    {
        ArgumentNullException.ThrowIfNull(generatorType);
        ArgumentException.ThrowIfNullOrWhiteSpace(memberName);

        _generatorType = generatorType;
        _generatorMember = memberName;
    }

    public string? GetExample()
    {
        if (_generatorType is null)
        {
            return _value;
        }

        const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;

        var method = _generatorType.GetMethod(_generatorMember!, flags, Type.EmptyTypes);
        if (method is not null)
        {
            return Convert.ToString(method.Invoke(null, null), CultureInfo.InvariantCulture);
        }

        var property = _generatorType.GetProperty(_generatorMember!, flags)
            ?? throw new InvalidOperationException(
                $"'{_generatorType.Name}.{_generatorMember}' is not a public static parameterless method or property.");

        return Convert.ToString(property.GetValue(null), CultureInfo.InvariantCulture);
    }
}
