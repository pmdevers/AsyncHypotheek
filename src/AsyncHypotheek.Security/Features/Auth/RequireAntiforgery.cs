using Microsoft.AspNetCore.Antiforgery;

namespace AsyncHypotheek.Security.Features.Auth;

/// <summary>Requires a valid antiforgery header (<c>X-XSRF-TOKEN</c>) on state-changing requests.</summary>
public sealed class RequireAntiforgery(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        if (!await antiforgery.IsRequestValidAsync(context.HttpContext))
        {
            return TypedResults.Json(
                new ApiError(ErrorCodes.AntiforgeryOngeldig, "Ongeldig of ontbrekend antiforgery-token."),
                statusCode: StatusCodes.Status400BadRequest);
        }

        return await next(context);
    }
}
