using Microsoft.Extensions.FileProviders;
using System.Reflection;

namespace AsyncHypotheek.Features.UI;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapUI(string? root = "Features/UI/dist")
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new ManifestEmbeddedFileProvider(Assembly.GetCallingAssembly(), root)
            });

            app.MapFallback(GetIndexHtml.Handle);

            return app;
        }
    }
}
