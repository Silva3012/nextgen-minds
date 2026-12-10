using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NextGenMinds.Api.Modules.Families.ChildSessions;
using NextGenMinds.Api.Modules.Families.KidMode;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.UnitTests.Families;

public sealed class KidModeCheckTests
{
    private static readonly Guid _familyId = Guid.NewGuid();
    private static readonly Guid _adultId = Guid.NewGuid();

    [Fact]
    public async Task GetStatusAsync_NoMarker_ReturnsOff()
    {
        var status = await KidModeCheck.GetStatusAsync(ContextWith(marker: null), Adult(_familyId, _adultId));

        Assert.Equal(KidModeStatus.Off, status);
    }

    [Fact]
    public async Task GetStatusAsync_MarkerForSameFamilyAndAdult_ReturnsKidModeOn()
    {
        var status = await KidModeCheck.GetStatusAsync(
            ContextWith(Marker(_familyId, _adultId)), Adult(_familyId, _adultId));

        Assert.Equal(KidModeStatus.KidModeOn, status);
    }

    [Fact]
    public async Task GetStatusAsync_MarkerForSameFamilyButOtherAdult_ReturnsOff()
    {
        var status = await KidModeCheck.GetStatusAsync(
            ContextWith(Marker(_familyId, Guid.NewGuid())), Adult(_familyId, _adultId));

        Assert.Equal(KidModeStatus.Off, status);
    }

    [Fact]
    public async Task GetStatusAsync_MarkerForOtherFamily_ReturnsOff()
    {
        var status = await KidModeCheck.GetStatusAsync(
            ContextWith(Marker(Guid.NewGuid(), _adultId)), Adult(_familyId, _adultId));

        Assert.Equal(KidModeStatus.Off, status);
    }

    [Fact]
    public async Task GetStatusAsync_ChildCookiePresent_ReturnsChildSessionActive()
    {
        var status = await KidModeCheck.GetStatusAsync(
            ContextWith(marker: null, child: true), Adult(_familyId, _adultId));

        Assert.Equal(KidModeStatus.ChildSessionActive, status);
    }

    private static ClaimsPrincipal Adult(Guid familyId, Guid adultId) =>
        new(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, adultId.ToString()),
                new Claim(AppClaimTypes.FamilyId, familyId.ToString()),
            ],
            "Identity.Application"));

    private static ClaimsPrincipal Marker(Guid familyId, Guid adultId) =>
        new(new ClaimsIdentity(
            [
                new Claim(AppClaimTypes.FamilyId, familyId.ToString()),
                new Claim(AppClaimTypes.AdultId, adultId.ToString()),
            ],
            KidModeAuth.Scheme));

    private static DefaultHttpContext ContextWith(ClaimsPrincipal? marker, bool child = false)
    {
        var results = new Dictionary<string, AuthenticateResult>
        {
            [KidModeAuth.Scheme] = marker is null
                ? AuthenticateResult.NoResult()
                : AuthenticateResult.Success(new AuthenticationTicket(marker, KidModeAuth.Scheme)),
            [ChildSessionAuth.Scheme] = child
                ? AuthenticateResult.Success(new AuthenticationTicket(
                    new ClaimsPrincipal(new ClaimsIdentity([new Claim(AppClaimTypes.ChildId, Guid.NewGuid().ToString())], ChildSessionAuth.Scheme)),
                    ChildSessionAuth.Scheme))
                : AuthenticateResult.NoResult(),
        };
        var services = new ServiceCollection()
            .AddSingleton<IAuthenticationService>(new StubAuthenticationService(results))
            .BuildServiceProvider();
        return new DefaultHttpContext { RequestServices = services };
    }

    private sealed class StubAuthenticationService(Dictionary<string, AuthenticateResult> results) : IAuthenticationService
    {
        public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) =>
            Task.FromResult(results[scheme!]);

        public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

        public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;

        public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    }
}
