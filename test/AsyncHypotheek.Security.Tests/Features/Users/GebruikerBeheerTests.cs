using AsyncHypotheek.Security.Domain;
using AsyncHypotheek.Security.Features.Auth;
using AsyncHypotheek.Security.Features.Users;
using AsyncHypotheek.Security.Tests.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace AsyncHypotheek.Security.Tests.Features.Users;

public class GebruikerBeheerTests
{
    private static Task<IResult> Assign(BeheerHarness h, string? cookie, Guid subject, string rol)
        => h.RunAsync(cookie, c => ChangeRollen.AssignAsync(
            subject, rol, c, h.Identity.Db, h.Producer, CancellationToken.None));

    private static Task<IResult> Remove(BeheerHarness h, string? cookie, Guid subject, string rol)
        => h.RunAsync(cookie, c => ChangeRollen.RemoveAsync(
            subject, rol, c, h.Identity.Db, h.Identity.Sessions, h.Producer, CancellationToken.None));

    private static Task<IResult> Deactivate(BeheerHarness h, string? cookie, Guid subject)
        => h.RunAsync(cookie, c => ChangeRollen.DeactivateAsync(
            subject, c, h.Identity.Db, h.Identity.Sessions, h.Producer, CancellationToken.None));

    private static async Task AssertErrorAsync(IResult result, int status, string code)
    {
        var json = (JsonHttpResult<ApiError>)result;
        await Assert.That(json.StatusCode).IsEqualTo(status);
        await Assert.That(json.Value!.Code).IsEqualTo(code);
    }

    public class Authorization
    {
        [Test]
        public async Task RejectsRequestWithoutCookieAs401AndRunsNoHandler()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);

            var result = await Assign(h, null, target.SubjectId, "Adviseur");

            await AssertErrorAsync(result, 401, ErrorCodes.NietIngelogd);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        [Arguments(Rol.Adviseur, Portal.Adviseur)]
        [Arguments(Rol.Klant, Portal.Klant)]
        public async Task RejectsNonBeheerderAs403(Rol rol, Portal portal)
        {
            using var h = await BeheerHarness.CreateAsync();
            var other = await h.AddUserAsync("andere@example.com", rol);
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);

            var result = await Assign(h, await h.CookieAsync(other, portal), target.SubjectId, "Adviseur");

            await AssertErrorAsync(result, 403, ErrorCodes.GeenToegang);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task RejectsBeheerderWhoLostTheRoleBeforeTheTokenExpired()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);
            var cookie = await h.CookieAsync();
            h.Actor.Rollen = [Rol.Klant];
            await h.Identity.Db.SaveChangesAsync();

            await AssertErrorAsync(await Assign(h, cookie, target.SubjectId, "Adviseur"), 403, ErrorCodes.GeenToegang);
        }

        [Test]
        public async Task RejectsDeactivatedBeheerderAndRevokedSession()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);
            var cookie = await h.CookieAsync();

            await h.Identity.Sessions.RevokeUserSessionsAsync(h.Actor.UserId, CancellationToken.None);
            await AssertErrorAsync(await Assign(h, cookie, target.SubjectId, "Adviseur"), 401, ErrorCodes.SessieOngeldig);

            var fresh = await h.CookieAsync();
            h.Actor.Gedeactiveerd = true;
            await h.Identity.Db.SaveChangesAsync();
            await AssertErrorAsync(await Assign(h, fresh, target.SubjectId, "Adviseur"), 403, ErrorCodes.GeenToegang);
        }
    }

    public class AssignRol
    {
        [Test]
        public async Task ProducesRolToegewezenAndRolesChangedWithActingBeheerder()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);

            var result = await Assign(h, await h.CookieAsync(), target.SubjectId, "adviseur");

            await Assert.That(result).IsTypeOf<Accepted>();
            await Assert.That(h.Producer.Produced.Select(x => x.Topic)).IsEquivalentTo(new[] { "user-events", "user-events" });
            await Assert.That(h.Producer.Produced.All(x => (UserKey)x.Key! == target.UserId)).IsTrue();
            await Assert.That(h.Producer.Produced[0].Value).IsEqualTo(new UserRolToegewezen(Rol.Adviseur, h.Actor.SubjectId));
            var changed = (RolesChanged)h.Producer.Produced[1].Value!;
            await Assert.That(changed.SubjectId).IsEqualTo(h.Actor.SubjectId);
            await Assert.That(changed.Rollen).IsEquivalentTo(new[] { Rol.Klant, Rol.Adviseur });
        }

        [Test]
        public async Task AlreadyHeldRoleIsANoOp()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);

            var result = await Assign(h, await h.CookieAsync(), target.SubjectId, "Klant");

            await Assert.That(result).IsTypeOf<Accepted>();
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        [Arguments("Onbekend")]
        [Arguments("99")]
        [Arguments("1")]
        public async Task RejectsUnknownRole(string rol)
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);

            await AssertErrorAsync(await Assign(h, await h.CookieAsync(), target.SubjectId, rol), 400, ErrorCodes.OngeldigeInvoer);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task UnknownUserIs404()
        {
            using var h = await BeheerHarness.CreateAsync();

            await AssertErrorAsync(await Assign(h, await h.CookieAsync(), Guid.NewGuid(), "Klant"), 404, ErrorCodes.GebruikerNietGevonden);
        }
    }

    public class RemoveRol
    {
        [Test]
        public async Task ProducesRolVerwijderdAndRevokesTheUsersSessions()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("jane@example.com", Rol.Klant, Rol.Adviseur);
            var session = await h.Identity.Sessions.StartAsync(target, CancellationToken.None);

            var result = await Remove(h, await h.CookieAsync(), target.SubjectId, "Klant");

            await Assert.That(result).IsTypeOf<Accepted>();
            await Assert.That(h.Producer.Produced[0].Value).IsEqualTo(new UserRolVerwijderd(Rol.Klant, h.Actor.SubjectId));
            await Assert.That(((RolesChanged)h.Producer.Produced[1].Value!).Rollen).IsEquivalentTo(new[] { Rol.Adviseur });
            await Assert.That(await h.Identity.Sessions.IsRevokedAsync(session.Claims.SessionId, CancellationToken.None)).IsTrue();
        }

        [Test]
        public async Task LastRoleCannotBeRemoved()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("klant@example.com", Rol.Klant);

            var result = await Remove(h, await h.CookieAsync(), target.SubjectId, "Klant");

            await AssertErrorAsync(result, 409, ErrorCodes.LaatsteRol);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task RoleNotHeldIsANoOp()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("jane@example.com", Rol.Klant, Rol.Adviseur);

            var result = await Remove(h, await h.CookieAsync(), target.SubjectId, "Acceptant");

            await Assert.That(result).IsTypeOf<Accepted>();
            await Assert.That(h.Producer.Produced).IsEmpty();
        }
    }

    public class Protections
    {
        [Test]
        public async Task BeheerderCannotChangeOwnRoles()
        {
            using var h = await BeheerHarness.CreateAsync();
            var cookie = await h.CookieAsync();

            await AssertErrorAsync(await Assign(h, cookie, h.Actor.SubjectId, "Klant"), 403, ErrorCodes.EigenRollenOnwijzigbaar);
            await AssertErrorAsync(await Remove(h, cookie, h.Actor.SubjectId, "Beheerder"), 403, ErrorCodes.EigenRollenOnwijzigbaar);
            await AssertErrorAsync(await Deactivate(h, cookie, h.Actor.SubjectId), 403, ErrorCodes.EigenRollenOnwijzigbaar);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task HoofdbeheerderCannotBeChangedDeactivatedOrReinvited()
        {
            using var h = await BeheerHarness.CreateAsync();
            var system = await h.AddUserAsync("hoofd@example.com", Rol.Beheerder);
            system.IsSystem = true;
            await h.Identity.Db.SaveChangesAsync();
            var cookie = await h.CookieAsync();

            await AssertErrorAsync(await Assign(h, cookie, system.SubjectId, "Klant"), 403, ErrorCodes.SysteemgebruikerOnwijzigbaar);
            await AssertErrorAsync(await Remove(h, cookie, system.SubjectId, "Beheerder"), 403, ErrorCodes.SysteemgebruikerOnwijzigbaar);
            await AssertErrorAsync(await Deactivate(h, cookie, system.SubjectId), 403, ErrorCodes.SysteemgebruikerOnwijzigbaar);
            var reissue = await h.RunAsync(cookie, c => ReissueInvite.HandleAsync(
                system.SubjectId, c, h.Identity.Db, h.Tokens, h.Producer, h.Options, CancellationToken.None));
            await AssertErrorAsync(reissue, 403, ErrorCodes.SysteemgebruikerOnwijzigbaar);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task AnotherBeheerderMayBeChanged()
        {
            using var h = await BeheerHarness.CreateAsync();
            var other = await h.AddUserAsync("ander@example.com", Rol.Beheerder, Rol.Klant);

            var result = await Remove(h, await h.CookieAsync(), other.SubjectId, "Beheerder");

            await Assert.That(result).IsTypeOf<Accepted>();
        }
    }

    public class DeactivateReactivate
    {
        [Test]
        public async Task DeactivateProducesEventsAndRevokesSessions()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("jane@example.com", Rol.Klant);
            var session = await h.Identity.Sessions.StartAsync(target, CancellationToken.None);

            var result = await Deactivate(h, await h.CookieAsync(), target.SubjectId);

            await Assert.That(result).IsTypeOf<Accepted>();
            await Assert.That(h.Producer.Produced[0].Value).IsEqualTo(new UserDeactivated(h.Actor.SubjectId));
            await Assert.That(((RolesChanged)h.Producer.Produced[1].Value!).Gedeactiveerd).IsTrue();
            await Assert.That(await h.Identity.Sessions.IsRevokedAsync(session.Claims.SessionId, CancellationToken.None)).IsTrue();
        }

        [Test]
        public async Task ReactivateProducesEventsOnlyForADeactivatedUser()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("jane@example.com", Rol.Klant);
            var cookie = await h.CookieAsync();
            Task<IResult> Reactivate() => h.RunAsync(cookie, c => ChangeRollen.ReactivateAsync(
                target.SubjectId, c, h.Identity.Db, h.Producer, CancellationToken.None));

            await Reactivate();
            await Assert.That(h.Producer.Produced).IsEmpty();

            target.Gedeactiveerd = true;
            await h.Identity.Db.SaveChangesAsync();
            await Reactivate();

            await Assert.That(h.Producer.Produced[0].Value).IsEqualTo(new UserReactivated(h.Actor.SubjectId));
            await Assert.That(((RolesChanged)h.Producer.Produced[1].Value!).Gedeactiveerd).IsFalse();
        }

        [Test]
        public async Task DeactivatedUserCannotRefreshTheSession()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("jane@example.com", Rol.Klant);
            var session = await h.Identity.Sessions.StartAsync(target, CancellationToken.None);
            target.Gedeactiveerd = true;
            await h.Identity.Db.SaveChangesAsync();

            var refreshed = await h.Identity.Sessions.RefreshAsync(session.RefreshToken, CancellationToken.None);

            await Assert.That(refreshed.Status).IsEqualTo(RefreshStatus.Invalid);
        }
    }

    public class ListAndSearch
    {
        [Test]
        public async Task ListsAndSearchesByEmailOrNameWithPaging()
        {
            using var h = await BeheerHarness.CreateAsync();
            await h.AddUserAsync("b-klant@example.com", Rol.Klant);
            await h.AddUserAsync("a-adviseur@example.com", Rol.Adviseur, Rol.Acceptant);
            var cookie = await h.CookieAsync();

            async Task<ListGebruikers.Response> List(string? zoek, int skip = 0, int take = 25)
            {
                var result = await h.RunAsync(cookie, c => ListGebruikers.HandleAsync(
                    h.Identity.Db, CancellationToken.None, zoek, skip, take));
                return ((Ok<ListGebruikers.Response>)result).Value!;
            }

            var all = await List(null);
            var search = await List("ADVISEUR");
            var page = await List(null, skip: 1, take: 1);

            await Assert.That(all.Total).IsEqualTo(3);
            await Assert.That(all.Items.Select(x => x.Email))
                .IsEquivalentTo(new[] { "a-adviseur@example.com", "b-klant@example.com", "beheer@example.com" });
            await Assert.That(search.Items.Single().Roles).IsEquivalentTo(new[] { "Adviseur", "Acceptant" });
            await Assert.That(page.Items.Single().Email).IsEqualTo("b-klant@example.com");
            await Assert.That(page.Total).IsEqualTo(3);
        }

        [Test]
        public async Task RejectsInvalidPaging()
        {
            using var h = await BeheerHarness.CreateAsync();
            var result = await h.RunAsync(await h.CookieAsync(), c => ListGebruikers.HandleAsync(
                h.Identity.Db, CancellationToken.None, null, -1, 25));

            await AssertErrorAsync(result, 400, ErrorCodes.OngeldigeInvoer);
        }
    }

    public class CreateAndInvite
    {
        private static Task<IResult> Create(BeheerHarness h, string? cookie, CreateGebruiker.Request request)
            => h.RunAsync(cookie, c => CreateGebruiker.HandleAsync(
                request, c, h.Identity.Db, h.Tokens, h.Producer, h.Options, CancellationToken.None));

        [Test]
        public async Task CreatesUserWithRolesInvitesAndReturnsTheOneTimeLink()
        {
            using var h = await BeheerHarness.CreateAsync();

            var result = await Create(h, await h.CookieAsync(),
                new("Nieuw@Example.com", "Nina", "Jansen", [Rol.Adviseur, Rol.Klant]));

            var json = (JsonHttpResult<CreateGebruiker.Response>)result;
            await Assert.That(json.StatusCode).IsEqualTo(201);
            await Assert.That(json.Value!.Email).IsEqualTo("nieuw@example.com");

            var key = UserKey.Create("nieuw@example.com");
            await Assert.That(h.Producer.Produced.All(x => (UserKey)x.Key! == key)).IsTrue();
            var created = (UserCreated)h.Producer.Produced[0].Value!;
            await Assert.That(created.SubjectId).IsEqualTo(json.Value.SubjectId);
            await Assert.That(created.Name).IsEqualTo("Nina Jansen");
            await Assert.That(created.PasswordHash).IsNull();
            await Assert.That(created.Roles).IsEquivalentTo(new[] { Rol.Klant, Rol.Adviseur });
            var invited = (UserInvited)h.Producer.Produced[1].Value!;
            await Assert.That(json.Value.InviteLink).IsEqualTo($"/adviseur/wachtwoord?token={Uri.EscapeDataString(invited.Token)}");
            await Assert.That(invited.ExpiresAt).IsEqualTo(h.Identity.Time.GetUtcNow().AddHours(48));

            // Only the hash is stored.
            var row = await h.Identity.Db.PasswordTokens.SingleAsync();
            await Assert.That(row.TokenHash).IsEqualTo(PasswordTokenService.Hash(invited.Token));
            await Assert.That(row.TokenHash).IsNotEqualTo(invited.Token);
        }

        [Test]
        public async Task ExistingEmailFailsWithGebruikerBestaat()
        {
            using var h = await BeheerHarness.CreateAsync();
            await h.AddUserAsync("jane@example.com", Rol.Klant);

            var result = await Create(h, await h.CookieAsync(), new("JANE@example.com", "Jane", "Doe", [Rol.Adviseur]));

            await AssertErrorAsync(result, 409, ErrorCodes.GebruikerBestaat);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task SecondCreateBeforeProjectionFailsOnTheOutstandingInvite()
        {
            using var h = await BeheerHarness.CreateAsync();
            var cookie = await h.CookieAsync();
            var request = new CreateGebruiker.Request("nieuw@example.com", "Nina", "Jansen", [Rol.Klant]);

            await Create(h, cookie, request);
            var second = await Create(h, cookie, request);

            await AssertErrorAsync(second, 409, ErrorCodes.GebruikerBestaat);
            await Assert.That(h.Producer.Produced.Count).IsEqualTo(2);
        }

        [Test]
        [Arguments("geen-email", "Nina", "Jansen", new[] { Rol.Klant })]
        [Arguments("nieuw@example.com", "", "Jansen", new[] { Rol.Klant })]
        [Arguments("nieuw@example.com", "Nina", " ", new[] { Rol.Klant })]
        [Arguments("nieuw@example.com", "Nina", "Jansen", new Rol[0])]
        [Arguments("nieuw@example.com", "Nina", "Jansen", new[] { (Rol)99 })]
        public async Task RejectsInvalidInput(string email, string voornaam, string achternaam, Rol[] roles)
        {
            using var h = await BeheerHarness.CreateAsync();

            var result = await Create(h, await h.CookieAsync(), new(email, voornaam, achternaam, roles));

            await AssertErrorAsync(result, 400, ErrorCodes.OngeldigeInvoer);
            await Assert.That(h.Producer.Produced).IsEmpty();
        }

        [Test]
        public async Task ReissueInvalidatesOlderTokensAndProducesANewInvite()
        {
            using var h = await BeheerHarness.CreateAsync();
            var target = await h.AddUserAsync("jane@example.com", Rol.Klant);
            var old = h.Tokens.Issue(target.UserId);
            await h.Identity.Db.SaveChangesAsync();

            var result = await h.RunAsync(await h.CookieAsync(), c => ReissueInvite.HandleAsync(
                target.SubjectId, c, h.Identity.Db, h.Tokens, h.Producer, h.Options, CancellationToken.None));

            var ok = (Ok<ReissueInvite.Response>)result;
            var invited = (UserInvited)h.Producer.Produced.Single().Value!;
            await Assert.That(ok.Value!.InviteLink).Contains(Uri.EscapeDataString(invited.Token));
            await Assert.That(await h.Tokens.FindValidAsync(old.Token, CancellationToken.None)).IsNull();
            await Assert.That(await h.Tokens.FindValidAsync(invited.Token, CancellationToken.None)).IsNotNull();
        }
    }
}
