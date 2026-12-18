using System.Net;
using NextGenMinds.Api.Shared.RateLimiting;

namespace NextGenMinds.UnitTests;

public sealed class ClientIpResolverTests
{
    private static readonly IPAddress _remote = IPAddress.Parse("10.1.2.3");

    private static string? Resolve(string? header) => ClientIpResolver.Resolve(header, _remote)?.ToString();

    [Fact]
    public void Resolve_PublicClientBehindPrivateProxies_ReturnsTheClient()
    {
        Assert.Equal("203.0.113.9", Resolve("203.0.113.9, 10.0.0.4, 100.64.1.1"));
    }

    [Fact]
    public void Resolve_SpoofedEntriesOnTheLeft_AreIgnored()
    {
        Assert.Equal("198.51.100.7", Resolve("1.2.3.4, 8.8.8.8, 198.51.100.7, 10.0.0.4"));
    }

    [Fact]
    public void Resolve_AllPrivateChain_FallsBackToRemoteAddress()
    {
        Assert.Equal("10.1.2.3", Resolve("10.0.0.1, 192.168.1.1, 172.16.0.5, 169.254.1.1, 127.0.0.1, 100.100.0.1"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Resolve_NoHeader_ReturnsRemoteAddress(string? header)
    {
        Assert.Equal("10.1.2.3", Resolve(header));
    }

    [Fact]
    public void Resolve_MalformedEntries_AreSkipped()
    {
        Assert.Equal("203.0.113.9", Resolve("203.0.113.9, not-an-ip, 999.1.1.1, , unknown"));
    }

    [Fact]
    public void Resolve_PublicIpv6_IsReturned()
    {
        Assert.Equal("2001:db8::1", Resolve("2001:db8::1, fd00::5, fe80::1, ::1"));
    }

    [Fact]
    public void Resolve_EntryWithPort_UsesTheAddress()
    {
        Assert.Equal("203.0.113.9", Resolve("203.0.113.9:4711, 10.0.0.1"));
        Assert.Equal("2001:db8::1", Resolve("[2001:db8::1]:443"));
    }

    [Fact]
    public void Resolve_Ipv4MappedPrivate_IsSkipped()
    {
        Assert.Equal("203.0.113.9", Resolve("203.0.113.9, ::ffff:10.0.0.1"));
    }

    [Theory]
    [InlineData("100.64.0.1", false)]
    [InlineData("100.127.255.255", false)]
    [InlineData("100.128.0.1", true)]
    [InlineData("172.15.0.1", true)]
    [InlineData("172.31.255.255", false)]
    [InlineData("172.32.0.1", true)]
    [InlineData("fc00::1", false)]
    [InlineData("fdff::1", false)]
    [InlineData("8.8.8.8", true)]
    public void IsPublic_Boundaries_AreClassifiedCorrectly(string address, bool expected)
    {
        Assert.Equal(expected, ClientIpResolver.IsPublic(IPAddress.Parse(address)));
    }
}
