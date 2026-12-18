using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using System.Text;

namespace AsyncHypotheek.Features.UI;

internal static class GetIndexHtml
{
    private static readonly Lazy<string> _indexHtml = new(LoadIndexHtml, LazyThreadSafetyMode.ExecutionAndPublication);

    internal static IResult Handle()
    {
        return Results.Content(_indexHtml.Value, "text/html");
    }

    private static string LoadIndexHtml()
    {
        var provider = new ManifestEmbeddedFileProvider(typeof(GetIndexHtml).Assembly, "Features/UI/Client/dist");
        var file = provider.GetFileInfo("index.html");
        if (!file.Exists)
        {
            throw new InvalidOperationException("Embedded UI resource 'Features/UI/Client/dist/index.html' was not found. Build the client before building the .NET application.");
        }

        using var stream = file.CreateReadStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: false);
        return reader.ReadToEnd();
    }
}
