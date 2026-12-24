using Microsoft.AspNetCore.Builder;

namespace AsyncHypotheek.Features.AntiForgery;

public static class Feature
{
    extension(WebApplication app)
    {
        public void MapAntiForgery(string prefix = "")
        {
            app.UseAntiforgery();

            var group = app.MapGroup($"{prefix}/antiforgery");
            group.MapGet(GetToken.Route, GetToken.HandleAsync);
        }
    }
}
