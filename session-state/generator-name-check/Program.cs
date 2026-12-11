using System.Text.Json;
using Examples;

var id = CaseId.New();
if (id == CaseId.Empty || CaseId.Parse(id.ToString()) != id ||
    JsonSerializer.Deserialize<CaseId>(JsonSerializer.Serialize(id)) != id)
    throw new InvalidOperationException("Custom ID did not round-trip.");
if (OrderId.From((Guid)id).ToString() != id.ToString())
    throw new InvalidOperationException("Default generated ID did not round-trip.");
_ = @class.New();
_ = Example.@class.New();
Console.WriteLine("Custom and default ID checks passed.");

namespace Examples
{
    [GenerateId("CaseId")]
    public class Dossier;

    [GenerateId]
    public class Order;

    [GenerateId("@class")]
    public struct KeywordExample;
}

namespace Example
{
    [GenerateId("@class")]
    public class AnotherExample;
}

#if INVALID_NAMES
[GenerateId("")]
public class EmptyName;
[GenerateId("not a name")]
public class InvalidName;
[GenerateId("class")]
public class KeywordName;
[GenerateId("New")]
public class GeneratedMemberName;
[GenerateId("@JsonConverter")]
public class EscapedMemberName;
[GenerateId(null)]
public class NullName;
#endif
