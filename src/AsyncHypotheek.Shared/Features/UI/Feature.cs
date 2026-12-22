using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.FileProviders;
using System.Reflection;

namespace AsyncHypotheek.Shared.Features.UI;

public static class Feature
{
    extension(WebApplication app)
    {
        public WebApplication MapUI(string path, Assembly? resources = null, string? root = null)
        {
            var ass = resources ?? Assembly.GetCallingAssembly();
            var r = root ?? "Features/UI/dist";

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new ManifestEmbeddedFileProvider(ass, r),
                RequestPath = path
            });

            app.MapFallback($"{path}/{{*rest:nonfile}}", () => GetIndexHtml.Handle(ass, r));

            return app;
        }
    }
}
