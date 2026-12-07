using System.IdentityModel.Tokens.Jwt;
using CS2Tracker_Api.Services;
using Microsoft.Extensions.Configuration;

namespace CS2Tracker_Tests.ServicesTests;

public class TokenServiceTests
{
    [Fact]
    public void CreateToken_ContainsIdentityClaimsAndConfiguredMetadata()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "this-is-a-test-key-that-is-long-enough-123456",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience"
            })
            .Build();
        var service = new TokenService(configuration);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(service.CreateToken("user-1", "alice"));

        Assert.Equal("test-issuer", token.Issuer);
        Assert.Equal("test-audience", token.Audiences.Single());
        Assert.Equal("user-1", token.Claims.Single(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier).Value);
        Assert.Equal("alice", token.Claims.Single(c => c.Type == System.Security.Claims.ClaimTypes.Name).Value);
        Assert.True(token.ValidTo > DateTime.UtcNow);
    }
}
