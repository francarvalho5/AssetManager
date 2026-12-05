using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AssetManagerApi.Services;
using Microsoft.Extensions.Configuration;

namespace AssetManagerApi.Tests;

public class TokenServiceTests
{
    private static IConfiguration CriarConfiguracao(string? jwtKey, string issuer = "AssetManagerApi", string audience = "AssetManagerClients", string expirationMinutes = "30")
    {
        var values = new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = issuer,
            ["Jwt:Audience"] = audience,
            ["Jwt:ExpirationMinutes"] = expirationMinutes
        };

        if (jwtKey is not null)
        {
            values["Jwt:Key"] = jwtKey;
        }

        return new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();
    }

    [Fact]
    public void GerarToken_ComConfiguracaoValida_DeveGerarJwtComClaimsEsperadas()
    {
        var config = CriarConfiguracao("chave-super-secreta-de-teste-com-mais-de-32-bytes!");
        var service = new TokenService(config);

        var (token, expiresAtUtc) = service.GerarToken("admin", "Admin");

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.True(expiresAtUtc > DateTime.UtcNow.AddMinutes(25));

        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.Equal("AssetManagerApi", parsed.Issuer);
        Assert.Contains("AssetManagerClients", parsed.Audiences);
        Assert.Equal("admin", parsed.Subject);
        Assert.Contains(parsed.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
    }

    [Fact]
    public void GerarToken_SemJwtKey_DeveLancarInvalidOperationException()
    {
        var config = CriarConfiguracao(jwtKey: null);
        var service = new TokenService(config);

        Assert.Throws<InvalidOperationException>(() => service.GerarToken("admin"));
    }

    [Fact]
    public void GerarToken_ComJwtKeyCurta_DeveLancarInvalidOperationException()
    {
        var config = CriarConfiguracao("chave-curta");
        var service = new TokenService(config);

        Assert.Throws<InvalidOperationException>(() => service.GerarToken("admin"));
    }
}
