using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Blog.Tests.Infrastructure;

/// <summary>
/// Stands in for Identity: signs tokens with a throwaway RSA key and serves the matching
/// discovery document and JWKS to the service under test through a stub HTTP handler.
/// </summary>
public sealed class TestJwtIssuer : IDisposable
{
    public const string Issuer = "harley-core-test";
    public const string Audience = "harley-core-api-test";
    public const string MetadataAddress = "http://identity.test/.well-known/openid-configuration";

    private const string JwksAddress = "http://identity.test/.well-known/jwks.json";
    private const string KeyId = "test-key-1";

    private readonly RSA _rsa = RSA.Create(2048);
    private readonly RSA _foreignRsa = RSA.Create(2048);
    private readonly SigningCredentials _credentials;
    private readonly SigningCredentials _foreignCredentials;
    private readonly JsonWebTokenHandler _handler = new();

    public TestJwtIssuer()
    {
        _credentials = new SigningCredentials(new RsaSecurityKey(_rsa) { KeyId = KeyId }, SecurityAlgorithms.RsaSha256);
        _foreignCredentials = new SigningCredentials(new RsaSecurityKey(_foreignRsa) { KeyId = KeyId }, SecurityAlgorithms.RsaSha256);
    }

    /// <summary>
    /// A foreign-key token carries the published key id but is signed by a different key,
    /// which must fail signature validation.
    /// </summary>
    public string CreateToken(
        Guid userId,
        string? displayName = "Test User",
        IEnumerable<string>? roles = null,
        string audience = Audience,
        TimeSpan? lifetime = null,
        bool signWithForeignKey = false)
    {
        var claims = new List<Claim>
        {
            new("sub", userId.ToString()),
            new("jti", Guid.NewGuid().ToString())
        };

        if (displayName is not null)
        {
            claims.Add(new Claim("name", displayName));
        }

        claims.AddRange((roles ?? Array.Empty<string>()).Select(r => new Claim("role", r)));

        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            Subject = new ClaimsIdentity(claims),
            NotBefore = now.AddMinutes(-30),
            Expires = now + (lifetime ?? TimeSpan.FromMinutes(15)),
            SigningCredentials = signWithForeignKey ? _foreignCredentials : _credentials
        };

        return _handler.CreateToken(descriptor);
    }

    public HttpMessageHandler CreateBackchannelHandler() => new StubIdentityHandler(this);

    public void Dispose()
    {
        _rsa.Dispose();
        _foreignRsa.Dispose();
    }

    private string DiscoveryJson() => JsonSerializer.Serialize(new
    {
        issuer = Issuer,
        jwks_uri = JwksAddress,
        id_token_signing_alg_values_supported = new[] { "RS256" }
    });

    private string JwksJson()
    {
        var parameters = _rsa.ExportParameters(includePrivateParameters: false);
        return JsonSerializer.Serialize(new
        {
            keys = new[]
            {
                new
                {
                    kty = "RSA",
                    use = "sig",
                    alg = "RS256",
                    kid = KeyId,
                    n = Base64UrlEncoder.Encode(parameters.Modulus),
                    e = Base64UrlEncoder.Encode(parameters.Exponent)
                }
            }
        });
    }

    private sealed class StubIdentityHandler(TestJwtIssuer issuer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/.well-known/openid-configuration" => issuer.DiscoveryJson(),
                "/.well-known/jwks.json" => issuer.JwksJson(),
                _ => null
            };

            var response = json is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };

            return Task.FromResult(response);
        }
    }
}