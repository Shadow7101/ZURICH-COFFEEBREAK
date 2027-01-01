using System.Net;
using CoffeeBreak.API.Security;

namespace CoffeeBreak.Tests.Unit;

public class RateLimitKeyTests
{
    [Theory]
    [InlineData("203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:203.0.113.7", "203.0.113.7")]
    [InlineData("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2::/64")]
    [InlineData("2001:db8:1:3::1", "2001:db8:1:3::/64")]
    public void Ipv6_conta_pelo_prefixo(string address, string key)
        => Assert.Equal(key, RateLimits.ClientKey(IPAddress.Parse(address)));

    [Fact]
    public void Sem_endereco_usa_uma_chave_so() => Assert.Equal("unknown", RateLimits.ClientKey(null));
}
