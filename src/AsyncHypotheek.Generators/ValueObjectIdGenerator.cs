using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System.Linq;
using System.Text;

namespace AsyncHypotheek.Generators;

[Generator]
public sealed class ValueObjectIdGenerator : IIncrementalGenerator
{
    private static readonly DiagnosticDescriptor InvalidTypeName = new(
        "AHGEN001",
        "Invalid generated ID type name",
        "'{0}' conflicts with a generated ID member",
        "SourceGeneration",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor InvalidDeclaration = new(
        "AHGEN002",
        "Invalid ID declaration",
        "'{0}' must be a non-generic, top-level partial record struct without a primary constructor or file-local accessibility",
        "SourceGeneration",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(static ctx =>
            ctx.AddSource("GenerateIdAttribute.g.cs", SourceText.From(TemplateHelper.LoadTemplate("GenerateIdAttribute.cs"), Encoding.UTF8)));

        var types = context.SyntaxProvider.ForAttributeWithMetadataName(
            "GenerateIdAttribute",
            static (node, _) => node is TypeDeclarationSyntax,
            static (ctx, _) => (Type: (INamedTypeSymbol)ctx.TargetSymbol, Declaration: (TypeDeclarationSyntax)ctx.TargetNode));

        context.RegisterSourceOutput(types, static (ctx, item) =>
        {
            var type = item.Type;
            var declaration = item.Declaration;
            if (declaration is not RecordDeclarationSyntax record ||
                !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ||
                !declaration.Modifiers.Any(SyntaxKind.PartialKeyword) ||
                declaration.Modifiers.Any(SyntaxKind.FileKeyword) ||
                type.DeclaringSyntaxReferences.Any(reference =>
                    reference.GetSyntax(ctx.CancellationToken) is RecordDeclarationSyntax { ParameterList: not null }) ||
                type.Arity != 0 || type.ContainingType is not null)
            {
                ctx.ReportDiagnostic(Diagnostic.Create(InvalidDeclaration, declaration.Identifier.GetLocation(), type.Name));
                return;
            }

            if (type.Name is "_value" or "New" or "Empty" or "From" or "Parse" or "TryParse" or "ToString" or "JsonConverter")
            {
                ctx.ReportDiagnostic(Diagnostic.Create(InvalidTypeName, declaration.Identifier.GetLocation(), type.Name));
                return;
            }

            var namespaceName = type.ContainingNamespace.IsGlobalNamespace
                ? string.Empty
                : type.ContainingNamespace.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
            var source = TemplateHelper.LoadTemplate("ValueObjectId.cs")
                .Replace("{{ namespace_declaration }}", namespaceName.Length == 0 ? string.Empty : $"namespace {namespaceName};")
                .Replace("{{ readonly_modifier }}", type.IsReadOnly ? "readonly " : string.Empty)
                .Replace("{{ type_name }}", declaration.Identifier.Text);

            var hintName = new StringBuilder();
            foreach (var character in type.ToDisplayString())
                hintName.Append(((int)character).ToString("X4"));

            ctx.AddSource($"{hintName}.Id.g.cs", SourceText.From(source, Encoding.UTF8));
        });
    }
}
