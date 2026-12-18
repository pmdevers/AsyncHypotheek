using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using System.Reflection;
using System.Text;

namespace AsyncHypotheek.Shared.Features.UI;

internal static class GetIndexHtml
{
    internal static IResult Handle(Assembly resources, string root)
    {
        return Results.Content(LoadIndexHtml(resources, root), "text/html");
    }

    private static string LoadIndexHtml(Assembly resources, string root)
    {
        var provider = new ManifestEmbeddedFileProvider(resources, root);
        var file = provider.GetFileInfo("index.html");
        if (!file.Exists)
        {
            throw new InvalidOperationException($"Embedded UI resource '{root}/index.html' was not found. Build the client before building the .NET application.");
        }

        using var stream = file.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: false);
        return reader.ReadToEnd();
    }
}
