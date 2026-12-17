using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Accounts;
using EnglishBridge.Models.Content;
using EnglishBridge.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class AccountServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_CreatesLearnerAndOpensSession()
    {
        await using var host = new AccountHost(database);
        var email = AccountSamples.UniqueEmail();

        var result = await host.Get<IAccountService>().RegisterAsync(new RegisterRequest(" " + email + " ", " Alex ", AccountSamples.Password, CefrLevel.B1), ct);

        result.Success.ShouldBeTrue();
        var profile = result.Data!.Session.Profile;
        profile.Email.ShouldBe(email);
        profile.DisplayName.ShouldBe("Alex");
        profile.StartingLevel.ShouldBe(CefrLevel.B1);
        profile.Roles.ShouldBe([Role.Learner]);
        result.Data.Session.AccessToken.ShouldNotBeNullOrEmpty();
        result.Data.RefreshToken.Persistent.ShouldBeTrue();
    }

    [Theory]
    [InlineData("short1", AccountErrorCodes.WeakPassword)]
    [InlineData("password1", AccountErrorCodes.WeakPassword)]
    [InlineData("PASSWORD1", AccountErrorCodes.WeakPassword)]
    public async Task Register_WeakPassword_IsRefused(string password, string expected)
    {
        await using var host = new AccountHost(database);

        var result = await host.Get<IAccountService>().RegisterAsync(new RegisterRequest(AccountSamples.UniqueEmail(), "Alex", password), ct);

        result.ErrorCode.ShouldBe(expected);
    }

    [Fact]
    public async Task Register_EightCharacters_IsAccepted()
    {
        await using var host = new AccountHost(database);

        var result = await host.Get<IAccountService>().RegisterAsync(new RegisterRequest(AccountSamples.UniqueEmail(), "Alex", "zq8#lmw2"), ct);

        result.Success.ShouldBeTrue();
    }

    [Fact]
    public async Task Register_EmailTakenIgnoringCase_IsRefused()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var email = AccountSamples.UniqueEmail();
        await accounts.RegisterAsync(new RegisterRequest(email, "Alex", AccountSamples.Password), ct);

        var result = await accounts.RegisterAsync(new RegisterRequest(email.ToUpperInvariant(), "Sam", AccountSamples.Password), ct);

        result.ErrorCode.ShouldBe(AccountErrorCodes.EmailTaken);
    }

    [Theory]
    [InlineData("not-an-email", "Alex", AccountErrorCodes.InvalidEmail)]
    [InlineData(null, "  ", AccountErrorCodes.InvalidDisplayName)]
    public async Task Register_InvalidFields_AreRefused(string? email, string displayName, string expected)
    {
        await using var host = new AccountHost(database);

        var result = await host.Get<IAccountService>().RegisterAsync(new RegisterRequest(email ?? AccountSamples.UniqueEmail(), displayName, AccountSamples.Password), ct);

        result.ErrorCode.ShouldBe(expected);
    }

    [Fact]
    public async Task Register_ConfiguredAdminEmail_GetsAdminRole()
    {
        var email = AccountSamples.UniqueEmail("admin");
        await using var host = new AccountHost(database, null, email);

        var result = await host.Get<IAccountService>().RegisterAsync(new RegisterRequest(email.ToUpperInvariant(), "Owner", AccountSamples.Password), ct);

        result.Data!.Session.Profile.Roles.ShouldBe([Role.Admin, Role.Learner]);
    }

    [Fact]
    public async Task Login_RightAndWrongPassword()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var email = AccountSamples.UniqueEmail();
        await accounts.RegisterAsync(new RegisterRequest(email, "Alex", AccountSamples.Password), ct);

        var wrong = await accounts.LoginAsync(new LoginRequest(email, "wrong-password"), ct);
        var unknown = await accounts.LoginAsync(new LoginRequest(AccountSamples.UniqueEmail(), "wrong-password"), ct);
        var right = await accounts.LoginAsync(new LoginRequest(email, AccountSamples.Password, RememberMe: false), ct);

        wrong.ErrorCode.ShouldBe(AccountErrorCodes.InvalidCredentials);
        unknown.ErrorCode.ShouldBe(AccountErrorCodes.InvalidCredentials);
        right.Success.ShouldBeTrue();
        right.Data!.RefreshToken.Persistent.ShouldBeFalse();
    }

    [Fact]
    public async Task Login_FiveFailures_LocksTheAccount()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var email = AccountSamples.UniqueEmail();
        await accounts.RegisterAsync(new RegisterRequest(email, "Alex", AccountSamples.Password), ct);

        for (var i = 0; i < 4; i++)
        {
            (await accounts.LoginAsync(new LoginRequest(email, "wrong-password"), ct)).ErrorCode.ShouldBe(AccountErrorCodes.InvalidCredentials);
        }

        (await accounts.LoginAsync(new LoginRequest(email, "wrong-password"), ct)).ErrorCode.ShouldBe(AccountErrorCodes.Locked);
        (await accounts.LoginAsync(new LoginRequest(email, AccountSamples.Password), ct)).ErrorCode.ShouldBe(AccountErrorCodes.Locked);
    }

    [Fact]
    public async Task Login_DisabledAccount_IsRefused()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var email = AccountSamples.UniqueEmail();
        var registered = await accounts.RegisterAsync(new RegisterRequest(email, "Alex", AccountSamples.Password), ct);
        var users = host.Get<UserManager<User>>();
        var user = (await users.FindByIdAsync(registered.Data!.Session.Profile.Id.ToString()))!;
        user.IsDisabled = true;
        await users.UpdateAsync(user);

        var login = await accounts.LoginAsync(new LoginRequest(email, AccountSamples.Password), ct);
        var refresh = await accounts.RefreshAsync(registered.Data.RefreshToken.Token, ct);

        login.ErrorCode.ShouldBe(AccountErrorCodes.Disabled);
        refresh.ErrorCode.ShouldBe(AccountErrorCodes.Disabled);
    }

    [Fact]
    public async Task Refresh_RotatesAndLogoutRevokes()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var registered = await accounts.RegisterAsync(new RegisterRequest(AccountSamples.UniqueEmail(), "Alex", AccountSamples.Password), ct);

        var refreshed = await accounts.RefreshAsync(registered.Data!.RefreshToken.Token, ct);
        await accounts.LogoutAsync(refreshed.Data!.RefreshToken.Token, ct);
        var afterLogout = await accounts.RefreshAsync(refreshed.Data.RefreshToken.Token, ct);

        refreshed.Data.Session.Profile.DisplayName.ShouldBe("Alex");
        afterLogout.ErrorCode.ShouldBe(AccountErrorCodes.InvalidRefreshToken);
    }

    [Fact]
    public async Task ChangePassword_ChangesStampAndRevokesOtherSessions()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var email = AccountSamples.UniqueEmail();
        var registered = await accounts.RegisterAsync(new RegisterRequest(email, "Alex", AccountSamples.Password), ct);
        var userId = registered.Data!.Session.Profile.Id;
        var stampBefore = (await host.Get<UserManager<User>>().FindByIdAsync(userId.ToString()))!.SecurityStamp;

        var wrong = await accounts.ChangePasswordAsync(userId, new ChangePasswordRequest("wrong-password", "another-good-one"), persistent: true, ct);
        var changed = await accounts.ChangePasswordAsync(userId, new ChangePasswordRequest(AccountSamples.Password, "another-good-one"), persistent: true, ct);

        wrong.ErrorCode.ShouldBe(AccountErrorCodes.InvalidCredentials);
        changed.Success.ShouldBeTrue();
        (await host.Get<UserManager<User>>().FindByIdAsync(userId.ToString()))!.SecurityStamp.ShouldNotBe(stampBefore);
        (await accounts.RefreshAsync(registered.Data.RefreshToken.Token, ct)).Success.ShouldBeFalse();
        (await accounts.RefreshAsync(changed.Data!.RefreshToken.Token, ct)).Success.ShouldBeTrue();
        (await accounts.LoginAsync(new LoginRequest(email, "another-good-one"), ct)).Success.ShouldBeTrue();
    }

    [Fact]
    public async Task UpdateProfile_ChangesNameAndLevel()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var registered = await accounts.RegisterAsync(new RegisterRequest(AccountSamples.UniqueEmail(), "Alex", AccountSamples.Password), ct);

        var updated = await accounts.UpdateProfileAsync(registered.Data!.Session.Profile.Id, new UpdateProfileRequest(" Sam ", CefrLevel.C1), ct);

        updated.Data!.DisplayName.ShouldBe("Sam");
        updated.Data.StartingLevel.ShouldBe(CefrLevel.C1);
    }

    [Fact]
    public async Task Delete_RequiresPasswordAndAnonymizesAuditLog()
    {
        await using var host = new AccountHost(database);
        var accounts = host.Get<IAccountService>();
        var registered = await accounts.RegisterAsync(new RegisterRequest(AccountSamples.UniqueEmail(), "Alex", AccountSamples.Password), ct);
        var userId = registered.Data!.Session.Profile.Id;
        var db = host.Get<EnglishBridgeDataContext>();
        db.AuditLog.Add(new AuditLogEntry { ActorType = ActorType.User, ActorId = userId, EntityType = "Item", EntityId = Guid.NewGuid(), Action = AuditAction.Created, OccurredAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);

        var wrong = await accounts.DeleteAsync(userId, new DeleteAccountRequest("wrong-password"), ct);
        var deleted = await accounts.DeleteAsync(userId, new DeleteAccountRequest(AccountSamples.Password), ct);

        wrong.ErrorCode.ShouldBe(AccountErrorCodes.InvalidCredentials);
        deleted.Success.ShouldBeTrue();
        (await db.Users.AnyAsync(u => u.Id == userId, ct)).ShouldBeFalse();
        (await db.AuditLog.AnyAsync(e => e.ActorId == userId, ct)).ShouldBeFalse();
        (await db.RefreshTokens.AnyAsync(t => t.UserId == userId, ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task Delete_LastAdmin_IsRefused()
    {
        var email = AccountSamples.UniqueEmail("admin");
        await using var host = new AccountHost(database, null, email);
        await host.RemoveAllAdminsAsync();
        var accounts = host.Get<IAccountService>();
        var registered = await accounts.RegisterAsync(new RegisterRequest(email, "Owner", AccountSamples.Password), ct);

        var result = await accounts.DeleteAsync(registered.Data!.Session.Profile.Id, new DeleteAccountRequest(AccountSamples.Password), ct);

        result.ErrorCode.ShouldBe(AccountErrorCodes.LastAdmin);
    }

    [Fact]
    public async Task Bootstrap_PromotesExistingAccountAndReassignsLegacyAuditLog()
    {
        var email = AccountSamples.UniqueEmail("owner");
        await using (var learner = new AccountHost(database))
        {
            await learner.Get<IAccountService>().RegisterAsync(new RegisterRequest(email, "Owner", AccountSamples.Password), ct);
        }

        await using var host = new AccountHost(database, null, email);
        var db = host.Get<EnglishBridgeDataContext>();
        var entryId = Guid.NewGuid();
        db.AuditLog.Add(new AuditLogEntry { ActorType = ActorType.User, ActorId = Api.Services.AdminBootstrapService.LegacyOwnerId, EntityType = "Item", EntityId = entryId, Action = AuditAction.Created, OccurredAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync(ct);

        await host.Get<IAdminBootstrapService>().ApplyConfiguredAdminsAsync(ct);

        var users = host.Get<UserManager<User>>();
        var owner = (await users.FindByEmailAsync(email))!;
        (await users.IsInRoleAsync(owner, Role.Admin)).ShouldBeTrue();
        (await db.AuditLog.AsNoTracking().SingleAsync(e => e.EntityId == entryId, ct)).ActorId.ShouldBe(owner.Id);
    }
}
