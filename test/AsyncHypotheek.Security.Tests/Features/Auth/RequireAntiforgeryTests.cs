using AsyncHypotheek.Security.Features.Auth;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class RequireAntiforgeryTests
{
    private sealed class FakeAntiforgery(bool valid) : IAntiforgery
    {
        public AntiforgeryTokenSet GetAndStoreTokens(HttpContext httpContext) => new("request", "cookie", "form", "header");
        public AntiforgeryTokenSet GetTokens(HttpContext httpContext) => GetAndStoreTokens(httpContext);
        public Task<bool> IsRequestValidAsync(HttpContext httpContext) => Task.FromResult(valid);
        public Task ValidateRequestAsync(HttpContext httpContext) => Task.CompletedTask;
        public void SetCookieTokenAndHeader(HttpContext httpContext) { }
    }

    private static ValueTask<object?> RunAsync(bool valid, out bool[] nextCalled)
    {
        var called = new bool[1];
        nextCalled = called;
        var context = new DefaultEndpointFilterInvocationContext(new DefaultHttpContext());
        return new RequireAntiforgery(new FakeAntiforgery(valid)).InvokeAsync(context, _ =>
        {
            called[0] = true;
            return ValueTask.FromResult<object?>("next");
        });
    }

    [Test]
    public async Task RejectsRequestWithoutValidTokenBeforeTheHandlerRuns()
    {
        var result = (JsonHttpResult<ApiError>)(await RunAsync(false, out var called))!;

        await Assert.That(result.StatusCode).IsEqualTo(400);
        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.AntiforgeryOngeldig);
        await Assert.That(called[0]).IsFalse();
    }

    [Test]
    public async Task PassesRequestWithValidToken()
    {
        var result = await RunAsync(true, out var called);

        await Assert.That(result).IsEqualTo("next");
        await Assert.That(called[0]).IsTrue();
    }
}
