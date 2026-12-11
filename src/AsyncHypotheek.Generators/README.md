# Source generators

`ValueObjectIdGenerator` is adapted from [dotnet-project-template](https://github.com/pmdevers/dotnet-project-template/blob/main/src/Generators/ValueObjectIdGenerator.cs). Apply `[GenerateId]` to a partial record struct to generate its GUID-backed implementation, including creation, parsing, conversion, and JSON serialization:

```csharp
[GenerateId]
public readonly partial record struct DossierId;
```

The declared name, namespace, accessibility, and readonly modifier are preserved. IDs must be top-level, non-generic declarations without a primary constructor or file-local accessibility. Their names must not conflict with generated members such as `New` or `JsonConverter`. The generated `New()` method requires .NET 9 or later.
