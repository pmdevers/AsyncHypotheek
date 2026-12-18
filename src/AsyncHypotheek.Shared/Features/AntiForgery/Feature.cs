using Microsoft.AspNetCore.Builder;

namespace AsyncHypotheek.Features.AntiForgery;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapAntiForgery()
        {
            app.UseAntiforgery();

            var group = app.MapGroup("antiforgery");
            group.MapGet(GetToken.Route, GetToken.HandleAsync);
        }
    }
}
