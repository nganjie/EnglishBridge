using System.Security.Claims;
using EnglishBridge.Api.Services;
using EnglishBridge.Entities.Data;
using EnglishBridge.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EnglishBridge.Tests.Services;

[Collection(DatabaseTestGroup.Name)]
public sealed class TokenServiceTests(TestDatabaseFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private readonly CancellationToken ct = TestContext.Current.CancellationToken;
    private readonly FakeTimeProvider clock = new(Now);

    [Fact]
    public async Task AccessToken_IsSignedAndCarriesIdentityRolesAndStamp()
    {
        var options = AccountSamples.Jwt();
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var service = new TokenService(context, options, clock);

        var token = service.CreateAccessToken(user, [Role.Learner, Role.Admin]);

        token.ExpiresAt.ShouldBe(Now.AddDays(2));
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = "EnglishBridge",
            ValidAudience = "EnglishBridge",
            IssuerSigningKey = TokenService.SigningKey(options.Value),
            ValidateLifetime = false,
        });
        result.IsValid.ShouldBeTrue();
        var claims = result.ClaimsIdentity;
        claims.FindFirst(JwtRegisteredClaimNames.Sub)!.Value.ShouldBe(user.Id.ToString());
        claims.FindFirst(JwtRegisteredClaimNames.Email)!.Value.ShouldBe(user.Email);
        claims.FindFirst(TokenService.NameClaim)!.Value.ShouldBe("Alex");
        claims.FindFirst(TokenService.StampClaim)!.Value.ShouldBe(user.SecurityStamp);
        claims.FindAll(TokenService.RoleClaim).Select(c => c.Value).ShouldBe([Role.Learner, Role.Admin], ignoreOrder: true);
    }

    [Fact]
    public async Task AccessToken_SignedWithAnotherKey_IsRejected()
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var token = new TokenService(context, AccountSamples.Jwt(), clock).CreateAccessToken(user, [Role.Learner]);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = "EnglishBridge",
            ValidAudience = "EnglishBridge",
            IssuerSigningKey = TokenService.SigningKey(AccountSamples.Jwt().Value),
            ValidateLifetime = false,
        });

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task RefreshToken_IsStoredHashedWithExpiry()
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var service = new TokenService(context, AccountSamples.Jwt(), clock);

        var issued = await service.IssueRefreshTokenAsync(user.Id, persistent: true, familyId: null, ct);

        issued.ExpiresAt.ShouldBe(Now.AddDays(30));
        issued.Persistent.ShouldBeTrue();
        var stored = await context.RefreshTokens.SingleAsync(t => t.UserId == user.Id, ct);
        stored.TokenHash.ShouldNotBe(issued.Token);
        stored.TokenHash.Length.ShouldBe(64);
    }

    [Fact]
    public async Task Rotate_ConsumesTokenAndIssuesNewOneInSameFamily()
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var service = new TokenService(context, AccountSamples.Jwt(), clock);
        var first = await service.IssueRefreshTokenAsync(user.Id, persistent: false, familyId: null, ct);
        clock.Advance(TimeSpan.FromDays(1));

        var rotated = await service.RotateAsync(first.Token, ct);

        rotated.Succeeded.ShouldBeTrue();
        rotated.UserId.ShouldBe(user.Id);
        rotated.Token!.Token.ShouldNotBe(first.Token);
        rotated.Token.Persistent.ShouldBeFalse();
        rotated.Token.ExpiresAt.ShouldBe(Now.AddDays(31));
        var tokens = await context.RefreshTokens.Where(t => t.UserId == user.Id).ToListAsync(ct);
        tokens.Select(t => t.FamilyId).Distinct().Count().ShouldBe(1);
        tokens.Count(t => t.ConsumedAt is not null).ShouldBe(1);
    }

    [Fact]
    public async Task Rotate_ReplayedToken_RevokesWholeFamily()
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var service = new TokenService(context, AccountSamples.Jwt(), clock);
        var first = await service.IssueRefreshTokenAsync(user.Id, persistent: true, familyId: null, ct);
        var second = await service.RotateAsync(first.Token, ct);

        var replay = await service.RotateAsync(first.Token, ct);
        var afterTheft = await service.RotateAsync(second.Token!.Token, ct);

        replay.Succeeded.ShouldBeFalse();
        afterTheft.Succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task Rotate_ExpiredUnknownOrRevokedToken_IsRefused()
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var service = new TokenService(context, AccountSamples.Jwt(), clock);
        var expiring = await service.IssueRefreshTokenAsync(user.Id, persistent: true, familyId: null, ct);
        var loggedOut = await service.IssueRefreshTokenAsync(user.Id, persistent: true, familyId: null, ct);
        await service.RevokeFamilyAsync(loggedOut.Token, ct);

        (await service.RotateAsync(loggedOut.Token, ct)).Succeeded.ShouldBeFalse();
        (await service.RotateAsync("unknown-token", ct)).Succeeded.ShouldBeFalse();
        clock.Advance(TimeSpan.FromDays(31));
        (await service.RotateAsync(expiring.Token, ct)).Succeeded.ShouldBeFalse();
    }

    [Fact]
    public async Task RevokeAll_RefusesEveryTokenOfTheUser()
    {
        await using var context = database.CreateContext();
        var user = await AccountSamples.CreateUserAsync(context, ct);
        var service = new TokenService(context, AccountSamples.Jwt(), clock);
        var phone = await service.IssueRefreshTokenAsync(user.Id, persistent: true, familyId: null, ct);
        var laptop = await service.IssueRefreshTokenAsync(user.Id, persistent: true, familyId: null, ct);

        await service.RevokeAllAsync(user.Id, ct);

        (await service.RotateAsync(phone.Token, ct)).Succeeded.ShouldBeFalse();
        (await service.RotateAsync(laptop.Token, ct)).Succeeded.ShouldBeFalse();
    }
}
