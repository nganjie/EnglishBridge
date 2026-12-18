using EnglishBridge.Api.Services.Interfaces;
using EnglishBridge.Entities.Data;
using EnglishBridge.Models.Accounts;
using EnglishBridge.Tests.Fixtures;
using Microsoft.AspNetCore.Identity;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class UserAdminServiceTests(TestDatabaseFixture database)
{
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;

    private async Task<SessionDto> RegisterAsync(AccountHost host, string? email = null, string name = "Alex") =>
        (await host.Get<IAccountService>().RegisterAsync(new RegisterRequest(email ?? AccountSamples.UniqueEmail(), name, AccountSamples.Password), ct)).Data!;

    [Fact]
    public async Task List_SearchesByEmailOrName_AndPages()
    {
        await using var host = new AccountHost(database);
        var marker = Guid.NewGuid().ToString("N")[..8];
        await RegisterAsync(host, $"{marker}-a@example.test", "Alpha");
        await RegisterAsync(host, $"{marker}-b@example.test", "Beta");
        var byName = await RegisterAsync(host, name: $"Gamma {marker}");

        var all = await host.Get<IUserAdminService>().ListAsync(new UserQuery(marker.ToUpperInvariant(), 0, 2), ct);
        var second = await host.Get<IUserAdminService>().ListAsync(new UserQuery(marker, 2, 2), ct);

        all.Data!.Meta.Total.ShouldBe(3);
        all.Data.Data.Count.ShouldBe(2);
        all.Data.Data[0].Id.ShouldBe(byName.Profile.Id);
        all.Data.Data.ShouldAllBe(u => !u.IsAdmin && !u.IsDisabled);
        second.Data!.Data.Count.ShouldBe(1);
    }

    [Fact]
    public async Task List_PercentIsLiteral()
    {
        await using var host = new AccountHost(database);
        await RegisterAsync(host);

        var result = await host.Get<IUserAdminService>().ListAsync(new UserQuery("%"), ct);

        result.Data!.Meta.Total.ShouldBe(0);
    }

    [Fact]
    public async Task SetAdmin_GrantsAndRemoves_ButNotYourselfNorLastAdmin()
    {
        await using var host = new AccountHost(database);
        await host.RemoveAllAdminsAsync();
        var admins = host.Get<IUserAdminService>();
        var first = await RegisterAsync(host);
        var second = await RegisterAsync(host);
        var firstId = first.Profile.Id;
        var secondId = second.Profile.Id;
        await host.Get<UserManager<User>>().AddToRoleAsync((await host.Get<UserManager<User>>().FindByIdAsync(firstId.ToString()))!, Role.Admin);

        (await admins.SetAdminAsync(firstId, firstId, false, ct)).ErrorCode.ShouldBe(AccountErrorCodes.NotYourself);
        (await admins.SetAdminAsync(secondId, firstId, false, ct)).ErrorCode.ShouldBe(AccountErrorCodes.LastAdmin);
        (await admins.SetAdminAsync(firstId, secondId, true, ct)).Data!.IsAdmin.ShouldBeTrue();
        (await admins.SetAdminAsync(secondId, firstId, false, ct)).Data!.IsAdmin.ShouldBeFalse();
        (await admins.SetAdminAsync(firstId, Guid.NewGuid(), true, ct)).ErrorCode.ShouldBe(AccountErrorCodes.NotFound);
    }

    [Fact]
    public async Task SetAdmin_ChangesStamp_SoTheAccessTokenIsRenewed()
    {
        await using var host = new AccountHost(database);
        var target = await RegisterAsync(host);
        var users = host.Get<UserManager<User>>();
        var stamp = (await users.FindByIdAsync(target.Profile.Id.ToString()))!.SecurityStamp;

        await host.Get<IUserAdminService>().SetAdminAsync(Guid.NewGuid(), target.Profile.Id, true, ct);

        (await users.FindByIdAsync(target.Profile.Id.ToString()))!.SecurityStamp.ShouldNotBe(stamp);
        (await host.Get<IAccountService>().RefreshAsync(target.Profile.Id, ct)).Data!.Profile.Roles.ShouldContain(Role.Admin);
    }

    [Fact]
    public async Task SetDisabled_RevokesSessions_AndCanBeUndone()
    {
        await using var host = new AccountHost(database);
        var email = AccountSamples.UniqueEmail();
        var target = await RegisterAsync(host, email);
        var admins = host.Get<IUserAdminService>();
        var accounts = host.Get<IAccountService>();

        (await admins.SetDisabledAsync(Guid.NewGuid(), target.Profile.Id, true, ct)).Data!.IsDisabled.ShouldBeTrue();
        (await accounts.RefreshAsync(target.Profile.Id, ct)).ErrorCode.ShouldBe(AccountErrorCodes.Disabled);
        (await accounts.LoginAsync(new LoginRequest(email, AccountSamples.Password), ct)).ErrorCode.ShouldBe(AccountErrorCodes.Disabled);

        await admins.SetDisabledAsync(Guid.NewGuid(), target.Profile.Id, false, ct);
        (await accounts.LoginAsync(new LoginRequest(email, AccountSamples.Password), ct)).Success.ShouldBeTrue();
    }

    [Fact]
    public async Task SetDisabled_NotYourselfNorLastAdmin()
    {
        await using var host = new AccountHost(database);
        await host.RemoveAllAdminsAsync();
        var admin = await RegisterAsync(host);
        var adminId = admin.Profile.Id;
        var users = host.Get<UserManager<User>>();
        await users.AddToRoleAsync((await users.FindByIdAsync(adminId.ToString()))!, Role.Admin);

        (await host.Get<IUserAdminService>().SetDisabledAsync(adminId, adminId, true, ct)).ErrorCode.ShouldBe(AccountErrorCodes.NotYourself);
        (await host.Get<IUserAdminService>().SetDisabledAsync(Guid.NewGuid(), adminId, true, ct)).ErrorCode.ShouldBe(AccountErrorCodes.LastAdmin);
    }

    [Fact]
    public async Task ResetPassword_GivesTemporaryPassword_ThatMustBeChanged()
    {
        await using var host = new AccountHost(database);
        var email = AccountSamples.UniqueEmail();
        var target = await RegisterAsync(host, email);
        var accounts = host.Get<IAccountService>();
        var users = host.Get<UserManager<User>>();
        var stamp = (await users.FindByIdAsync(target.Profile.Id.ToString()))!.SecurityStamp;

        var reset = await host.Get<IUserAdminService>().ResetPasswordAsync(Guid.NewGuid(), target.Profile.Id, ct);

        var temporary = reset.Data!.TemporaryPassword;
        temporary.Length.ShouldBe(14);
        // Tampon changé : les jetons déjà émis sont refusés.
        (await users.FindByIdAsync(target.Profile.Id.ToString()))!.SecurityStamp.ShouldNotBe(stamp);
        (await accounts.LoginAsync(new LoginRequest(email, AccountSamples.Password), ct)).Success.ShouldBeFalse();
        var login = await accounts.LoginAsync(new LoginRequest(email, temporary), ct);
        login.Data!.Profile.MustChangePassword.ShouldBeTrue();
        var changed = await accounts.ChangePasswordAsync(target.Profile.Id, new ChangePasswordRequest(temporary, "my-new-secret"), ct);
        changed.Data!.Profile.MustChangePassword.ShouldBeFalse();
    }
}
