using System.Net;
using System.Net.Sockets;

namespace NextGenMinds.Api.Shared.RateLimiting;

/// <summary>
/// Works out the client address from <c>X-Forwarded-For</c> without knowing how many proxies sit in front of the API.
/// Entries are read from the right (the side our own proxies write to); private, loopback, link-local and similar addresses are
/// our own infrastructure, so they are skipped. The first public address is the client. Anything further left is a claim the
/// client made itself and is never read.
/// </summary>
public static class ClientIpResolver
{
    // Carrier-grade NAT (RFC 6598): used inside some cloud networks, never a client we can tell apart.
    private static readonly IPNetwork _carrierGradeNat = IPNetwork.Parse("100.64.0.0/10");
    private static readonly IPNetwork _uniqueLocal = IPNetwork.Parse("fc00::/7");
    private static readonly IPNetwork _linkLocalV6 = IPNetwork.Parse("fe80::/10");

    /// <summary>The first public address in the header, right to left; the connection's own address if there is none.</summary>
    public static IPAddress? Resolve(string? forwardedFor, IPAddress? remoteAddress)
    {
        if (!string.IsNullOrWhiteSpace(forwardedFor))
        {
            var entries = forwardedFor.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            for (var i = entries.Length - 1; i >= 0; i--)
            {
                if (TryParseEntry(entries[i], out var address) && IsPublic(address))
                {
                    return address;
                }
            }
        }

        return remoteAddress;
    }

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address) || address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var b = address.GetAddressBytes();
            return !(b[0] == 10
                || (b[0] == 172 && b[1] is >= 16 and <= 31)
                || (b[0] == 192 && b[1] == 168)
                || (b[0] == 169 && b[1] == 254)
                || b[0] == 0
                || _carrierGradeNat.Contains(address));
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            && !_uniqueLocal.Contains(address)
            && !_linkLocalV6.Contains(address);
    }

    // Entries may carry a port ("203.0.113.5:4711", "[2001:db8::1]:443"); anything that is not an address is skipped.
    private static bool TryParseEntry(string entry, out IPAddress address)
    {
        if (IPAddress.TryParse(entry, out var parsed))
        {
            address = parsed;
            return true;
        }

        if (IPEndPoint.TryParse(entry, out var endpoint))
        {
            address = endpoint.Address;
            return true;
        }

        address = IPAddress.None;
        return false;
    }
}
