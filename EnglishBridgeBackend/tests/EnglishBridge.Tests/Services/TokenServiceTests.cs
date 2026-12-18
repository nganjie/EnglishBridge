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
        var service = new TokenService(options, clock);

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
        var token = new TokenService(AccountSamples.Jwt(), clock).CreateAccessToken(user, [Role.Learner]);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = "EnglishBridge",
            ValidAudience = "EnglishBridge",
            IssuerSigningKey = TokenService.SigningKey(AccountSamples.Jwt().Value),
            ValidateLifetime = false,
        });

        result.IsValid.ShouldBeFalse();
    }
}
