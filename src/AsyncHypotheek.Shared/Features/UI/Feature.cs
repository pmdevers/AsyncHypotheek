using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.FileProviders;

namespace AsyncHypotheek.Features.UI;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapUI()
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new ManifestEmbeddedFileProvider(typeof(Feature).Assembly, "Features/UI/Client/dist")
            });

            app.MapFallback(GetIndexHtml.Handle);

            return app;
        }
    }
}
