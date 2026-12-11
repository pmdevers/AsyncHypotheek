using System;
using System.IO;
using System.Text;

namespace AsyncHypotheek.Generators;

internal static class TemplateHelper
{
    public static string LoadTemplate(string name)
    {
        var resourceName = $"{typeof(TemplateHelper).Namespace}.Templates.{name}";
        using var stream = typeof(TemplateHelper).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Could not find embedded resource: {resourceName}");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
