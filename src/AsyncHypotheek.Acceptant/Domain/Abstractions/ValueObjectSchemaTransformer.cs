using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using System.Reflection;
using System.Text.Json.Nodes;

namespace AsyncHypotheek.Acceptant.Domain.Abstractions;

public sealed class ValueObjectSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(OpenApiSchema schema, OpenApiSchemaTransformerContext context, CancellationToken cancellationToken)
    {
        var type = context.JsonTypeInfo.Type;
        var exampleAttribute = type.GetCustomAttribute<ValueObjectExampleAttribute>();
        if (exampleAttribute is null && !type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IValueObject<>)))
        {
            return Task.CompletedTask;
        }

        schema.Type = JsonSchemaType.String;
        schema.Properties?.Clear();
        schema.Required?.Clear();
        schema.Items = null;
        schema.AdditionalProperties = null;

        var example = exampleAttribute?.GetExample();
        if (example is not null)
        {
            schema.Examples = [JsonValue.Create(example)];
        }

        return Task.CompletedTask;
    }
}
