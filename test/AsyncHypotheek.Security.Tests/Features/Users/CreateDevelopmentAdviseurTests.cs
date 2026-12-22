using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class CreateDevelopmentAdviseurTests
{
    private sealed class Environment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Security";
        public string ContentRootPath { get; set; } = "/";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static Task<IResult> CreateAsync(
        IdentityHarness harness,
        RecordingProducer producer,
        string email = "jane@example.com",
        string password = IdentityHarness.Password,
        string? name = null,
        string environment = "Development")
        => CreateDevelopmentAdviseur.HandleAsync(
            new CreateDevelopmentAdviseur.Request(email, password, name),
            harness.Db,
            harness.Hasher,
            producer,
            Microsoft.Extensions.Options.Options.Create(harness.Options),
            new Environment(environment),
            CancellationToken.None);

    [Test]
    public async Task DevelopmentRequestCreatesHashedAdviseurUserEvent()
    {
        using var harness = new IdentityHarness();
        var producer = new RecordingProducer();

        var result = (Accepted<CreateDevelopmentAdviseur.Response>)await CreateAsync(harness, producer);

        var (topic, key, value) = producer.Produced.Single();
        var created = (UserCreated)value!;
        var user = new User
        {
            UserId = (UserKey)key!,
            SubjectId = created.SubjectId,
            Name = created.Name
        };

        await Assert.That(result.Value!.Email).IsEqualTo("jane@example.com");
        await Assert.That(topic).IsEqualTo(UserProjector.EventsTopic);
        await Assert.That(user.UserId).IsEqualTo(UserKey.Create(UserDomain.Adviseur, "jane@example.com"));
        await Assert.That(harness.Hasher.VerifyHashedPassword(user, created.PasswordHash!, IdentityHarness.Password))
            .IsNotEqualTo(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed);
        await Assert.That(created.PasswordHash).IsNotEqualTo(IdentityHarness.Password);
    }

    [Test]
    public async Task ExistingAdviseurEmailReturnsConflict()
    {
        using var harness = new IdentityHarness();
        await harness.AddUserAsync();
        var producer = new RecordingProducer();

        var result = (Conflict<ApiError>)await CreateAsync(harness, producer);

        await Assert.That(result.Value!.Code).IsEqualTo("gebruiker_bestaat_al");
        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task ShortPasswordReturnsBadRequest()
    {
        using var harness = new IdentityHarness();
        var producer = new RecordingProducer();

        var result = (BadRequest<ApiError>)await CreateAsync(harness, producer, password: "kort");

        await Assert.That(result.Value!.Code).IsEqualTo("ongeldige_invoer");
        await Assert.That(producer.Produced).IsEmpty();
    }

    [Test]
    public async Task NonDevelopmentRequestIsNotFound()
    {
        using var harness = new IdentityHarness();
        var producer = new RecordingProducer();

        var result = await CreateAsync(harness, producer, environment: "Production");

        await Assert.That(result).IsTypeOf<NotFound>();
        await Assert.That(producer.Produced).IsEmpty();
    }
}
