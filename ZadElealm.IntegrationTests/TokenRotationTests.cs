using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using ZadElealm.Core.Repositories;
using ZadElealm.Repository.Data.Datbases;

namespace ZadElealm.IntegrationTests;

public sealed class TokenRotationTests : IClassFixture<ZadElealmApiFactory>
{
    private const string InvalidToken = "رمز غير صالح.";
    private const string InvalidRefreshToken = "رمز تحديث غير صالح.";
    private readonly ZadElealmApiFactory _factory;

    public TokenRotationTests(ZadElealmApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_IssuesTokensWithTheConfiguredLifetime()
    {
        using var client = CreateClient();
        var before = DateTime.UtcNow;

        var pair = await LoginAsync(client);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(pair.Token);
        Assert.Equal("ZadElealm", jwt.Issuer);
        Assert.Equal("ZadElealm", Assert.Single(jwt.Audiences));
        Assert.InRange(jwt.ValidTo, before.AddMinutes(59), DateTime.UtcNow.AddMinutes(61));
        using var scope = _factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .RefreshTokens.AsNoTracking().SingleAsync(token => token.Token == pair.RefreshToken);
        Assert.Equal(jwt.Id, stored.JwtId);
        Assert.False(stored.Used);
        Assert.False(stored.IsRevoked);
        Assert.InRange(stored.ExpiryDate, before.AddMonths(6).AddMinutes(-1), DateTime.UtcNow.AddMonths(6));
    }

    [Fact]
    public async Task RefreshToken_CanBeRedeemedOnlyOnce()
    {
        using var client = CreateClient();
        var pair = await LoginAsync(client);

        var first = await PostPairAsync(client, "refresh-token", pair);
        var replay = await PostPairAsync(client, "refresh-token", pair);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        await AssertRejectedAsync(replay, InvalidRefreshToken);
        using var scope = _factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .RefreshTokens.AsNoTracking().SingleAsync(token => token.Token == pair.RefreshToken);
        Assert.True(stored.Used);
        Assert.True(stored.IsRevoked);
    }

    [Fact]
    public async Task RefreshToken_RejectsAForeignAccessToken_WithoutSpendingTheRefreshToken()
    {
        using var client = CreateClient();
        var pair = await LoginAsync(client);
        var other = await LoginAsync(client);

        var mismatched = await PostPairAsync(client, "refresh-token", pair with { Token = other.Token });
        var malformed = await PostPairAsync(client, "refresh-token", pair with { Token = "not-a-token" });
        var unknown = await PostPairAsync(client, "refresh-token", pair with { RefreshToken = "unknown" });
        var valid = await PostPairAsync(client, "refresh-token", pair);

        await AssertRejectedAsync(mismatched, InvalidToken);
        await AssertRejectedAsync(malformed, InvalidToken);
        await AssertRejectedAsync(unknown, InvalidRefreshToken);
        Assert.Equal(HttpStatusCode.OK, valid.StatusCode);
    }

    [Fact]
    public async Task RevokedRefreshToken_CannotBeUsedOrRevokedAgain()
    {
        using var client = CreateClient();
        var pair = await LoginAsync(client);

        await AssertRevokeAnswerAsync(client, pair, true, "تم إلغاء الرمز.");
        await AssertRevokeAnswerAsync(client, pair, false, "تم إلغاء الرمز بالفعل.");
        await AssertRevokeAnswerAsync(client, pair with { RefreshToken = "unknown" }, false, InvalidRefreshToken);
        await AssertRejectedAsync(await PostPairAsync(client, "refresh-token", pair), InvalidRefreshToken);
    }

    [Fact]
    public async Task RefreshToken_StaysUsableWhenIssuingItsReplacementFails()
    {
        using var client = CreateClient();
        var pair = await LoginAsync(client);
        using (var scope = _factory.Services.CreateScope())
        {
            var refreshTokens = scope.ServiceProvider.GetRequiredService<IRefreshTokenRepository>();
            var stored = await refreshTokens.FindAsync(pair.RefreshToken);

            await Assert.ThrowsAsync<InvalidOperationException>(() => refreshTokens.RedeemAsync<string>(
                stored!.Id, DateTime.UtcNow, () => throw new InvalidOperationException()));
        }

        Assert.Equal(HttpStatusCode.OK, (await PostPairAsync(client, "refresh-token", pair)).StatusCode);
    }

    private static async Task AssertRevokeAnswerAsync(
        HttpClient client, TokenPair pair, bool expectedResult, string expectedMessage)
    {
        var response = await PostPairAsync(client, "revoke-token", pair);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");
        Assert.Equal(expectedResult, data.GetProperty("result").GetBoolean());
        Assert.Equal(expectedMessage, data.GetProperty("message").GetString());
    }

    private static async Task AssertRejectedAsync(HttpResponseMessage response, string expectedMessage)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(expectedMessage, document.RootElement.GetProperty("message").GetString());
    }

    private static Task<HttpResponseMessage> PostPairAsync(HttpClient client, string action, TokenPair pair)
        => client.PostAsJsonAsync($"/api/Account/{action}", new
        {
            token = pair.Token,
            refreshToken = pair.RefreshToken
        });

    private static async Task<TokenPair> LoginAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/Account/login", new
        {
            email = "user@test.com",
            password = ZadElealmApiFactory.TestUserPassword
        });
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = document.RootElement.GetProperty("data");
        return new TokenPair(
            data.GetProperty("token").GetString()!,
            data.GetProperty("refreshToken").GetString()!);
    }

    private HttpClient CreateClient()
        => _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

    private sealed record TokenPair(string Token, string RefreshToken);
}
