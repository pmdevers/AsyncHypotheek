using AsyncHypotheek.Domain.Abstractions;
using Microsoft.AspNetCore.OpenApi;

namespace AsyncHypotheek.Shared.Features.OpenApi;

public static class Feature
{
    extension(OpenApiOptions options)
    {
        public OpenApiOptions WithValueObjects()
        {
            options.CreateSchemaReferenceId = type => type.Type.DeclaringType is { } parentType
                    ? $"{parentType.Name}{type.Type.Name}"
                    : type.Type.Name;
            options.AddSchemaTransformer<ValueObjectSchemaTransformer>();

            return options;
        }
    }
}
