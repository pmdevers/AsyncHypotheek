using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Security.Tests.Features.Auth;

public class SetPasswordTests
{
    private const string NewPassword = "Another-Horse-42";

    private sealed class Fixture : IDisposable
    {
        public IdentityHarness Harness { get; } = new();
        public RecordingProducer Producer { get; } = new();
        public PasswordTokenService Tokens { get; }
        public User User { get; private set; } = default!;
        public string Token { get; private set; } = default!;

        public Fixture()
        {
            Tokens = new PasswordTokenService(Harness.Db, Harness.Time, Microsoft.Extensions.Options.Options.Create(Harness.Options));
        }

        public async Task<Fixture> InviteAsync()
        {
            User = new User { UserId = UserKey.Create(UserDomain.Adviseur, "jane@example.com"), SubjectId = Guid.NewGuid(), Name = "Jane" };
            Harness.Db.Users.Add(User);
            Token = Tokens.Issue(User.UserId).Token;
            await Harness.Db.SaveChangesAsync();
            return this;
        }

        public Task<IResult> SetAsync(string token, string password)
            => SetPassword.HandleAsync(
                new SetPassword.Request(token, password), Harness.Db, Tokens, Harness.Hasher, Producer,
                Microsoft.Extensions.Options.Options.Create(Harness.Options), CancellationToken.None);

        public void Dispose() => Harness.Dispose();
    }

    [Test]
    public async Task ValidTokenProducesPasswordChangedAndConsumesToken()
    {
        using var f = await new Fixture().InviteAsync();

        var result = await f.SetAsync(f.Token, NewPassword);

        await Assert.That(result).IsTypeOf<Accepted>();
        var (topic, key, value) = f.Producer.Produced.Single();
        await Assert.That(topic).IsEqualTo("user-events");
        await Assert.That(key).IsEqualTo(f.User.UserId);
        var changed = (UserPasswordChanged)value!;
        await Assert.That(f.Harness.Hasher.VerifyHashedPassword(f.User, changed.PasswordHash, NewPassword))
            .IsNotEqualTo(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed);
        await Assert.That((await f.Harness.Db.PasswordTokens.SingleAsync()).ConsumedAt).IsNotNull();
    }

    [Test]
    public async Task TokenCanOnlyBeUsedOnce()
    {
        using var f = await new Fixture().InviteAsync();
        await f.SetAsync(f.Token, NewPassword);

        var second = (JsonHttpResult<ApiError>)await f.SetAsync(f.Token, NewPassword);

        await Assert.That(second.StatusCode).IsEqualTo(400);
        await Assert.That(second.Value!.Code).IsEqualTo(ErrorCodes.UitnodigingOngeldig);
        await Assert.That(f.Producer.Produced.Count).IsEqualTo(1);
    }

    [Test]
    public async Task ExpiredTokenIsRejected()
    {
        using var f = await new Fixture().InviteAsync();
        f.Harness.Time.Advance(TimeSpan.FromHours(48));

        var result = (JsonHttpResult<ApiError>)await f.SetAsync(f.Token, NewPassword);

        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.UitnodigingOngeldig);
        await Assert.That(f.Producer.Produced).IsEmpty();
    }

    [Test]
    public async Task UnknownTokenIsRejected()
    {
        using var f = await new Fixture().InviteAsync();

        var result = (JsonHttpResult<ApiError>)await f.SetAsync("onbekend", NewPassword);

        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.UitnodigingOngeldig);
        await Assert.That(f.Producer.Produced).IsEmpty();
    }

    [Test]
    public async Task TooShortPasswordIsRejectedAndKeepsTokenValid()
    {
        using var f = await new Fixture().InviteAsync();

        var result = (JsonHttpResult<ApiError>)await f.SetAsync(f.Token, "kort");

        await Assert.That(result.Value!.Code).IsEqualTo(ErrorCodes.WachtwoordOngeldig);
        await Assert.That(f.Producer.Produced).IsEmpty();
        await Assert.That((await f.Harness.Db.PasswordTokens.SingleAsync()).ConsumedAt).IsNull();
    }

    [Test]
    public async Task InvitedUserWithoutPasswordCannotLogIn()
    {
        using var h = new IdentityHarness();
        h.Db.Users.Add(new User { UserId = UserKey.Create(UserDomain.Adviseur, "jane@example.com"), SubjectId = Guid.NewGuid(), Name = "Jane" });
        await h.Db.SaveChangesAsync();

        var result = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), UserDomain.Adviseur, "jane@example.com", "");

        await Assert.That(result.StatusCode).IsEqualTo(401);
        var withPassword = (JsonHttpResult<ApiError>)await h.LoginAsync(
            IdentityHarness.NewContext(), UserDomain.Adviseur, "jane@example.com", IdentityHarness.Password);
        await Assert.That(withPassword.Value!.Code).IsEqualTo(ErrorCodes.OnjuisteGegevens);
    }
}
