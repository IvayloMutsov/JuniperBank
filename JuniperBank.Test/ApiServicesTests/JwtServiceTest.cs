using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Testing.Platform.Configurations;
using NUnit.Framework;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

[TestFixture]
public class JwtServiceTests
{
    private JwtService _jwtService = null!;
    private Microsoft.Extensions.Configuration.IConfiguration _configuration = null!;

    private const string SecretKey =
        "ThisIsASecretKeyForJwtTokenGeneration123456";

    [SetUp]
    public void Setup()
    {
        var settings = new Dictionary<string, string?>
        {
            { "Jwt:Key", SecretKey },
            { "Jwt:Issuer", "MyApp" },
            { "Jwt:Audience", "MyAppUsers" },
            { "Jwt:ExpirationInMinutes", "60" }
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings)
            .Build();

        _jwtService = new JwtService(_configuration);
    }

    [Test]
    public void GenerateToken_ReturnsValidJwtToken()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";
        var role = "Admin";

        // Act
        var token = _jwtService.GenerateToken(
            userId, email, role);

        // Assert
        Assert.That(token, Is.Not.Null.And.Not.Empty);

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        Assert.That(jwtToken, Is.Not.Null);
    }

    [Test]
    public void GenerateToken_ContainsCorrectClaims()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var email = "test@example.com";
        var role = "Admin";

        // Act
        var token = _jwtService.GenerateToken(
            userId, email, role);

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        Assert.That(
            jwtToken.Claims.First(c =>
                c.Type == ClaimTypes.NameIdentifier).Value,
            Is.EqualTo(userId.ToString()));

        Assert.That(
            jwtToken.Claims.First(c =>
                c.Type == ClaimTypes.Email).Value,
            Is.EqualTo(email));

        Assert.That(
            jwtToken.Claims.First(c =>
                c.Type == ClaimTypes.Role).Value,
            Is.EqualTo(role));
    }

    [Test]
    public void GenerateToken_ContainsCorrectIssuerAndAudience()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var token = _jwtService.GenerateToken(
            userId, "test@example.com", "User");

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        Assert.That(jwtToken.Issuer, Is.EqualTo("MyApp"));

        Assert.That(
            jwtToken.Audiences,
            Does.Contain("MyAppUsers"));
    }

    [Test]
    public void GenerateToken_ExpiresAfterConfiguredTime()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var beforeGeneration = DateTime.UtcNow;

        // Act
        var token = _jwtService.GenerateToken(
            userId, "test@example.com", "User");

        var afterGeneration = DateTime.UtcNow;

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        var expectedExpiration = beforeGeneration.AddMinutes(60);

        Assert.That(
            jwtToken.ValidTo,
            Is.InRange(
                expectedExpiration.AddSeconds(-1),
                afterGeneration.AddMinutes(60).AddSeconds(1)
            ));
    }

    [Test]
    public void GenerateToken_UsesHmacSha256Algorithm()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var token = _jwtService.GenerateToken(
            userId, "test@example.com", "User");

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        Assert.That(
            jwtToken.Header.Alg,
            Is.EqualTo("HS256"));
    }

    [Test]
    public void GenerateToken_HasValidSignature()
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var token = _jwtService.GenerateToken(
            userId, "test@example.com", "User");

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "MyApp",

            ValidateAudience = true,
            ValidAudience = "MyAppUsers",

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(SecretKey)),

            ValidateLifetime = true
        };

        var handler = new JwtSecurityTokenHandler();

        // Assert
        Assert.DoesNotThrow(() =>
        {
            handler.ValidateToken(
                token,
                validationParameters,
                out var validatedToken);
        });
    }
}