using Assignment_2.AdminAPI.Controllers;
using Assignment_2.AdminAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Xunit;

namespace Assignment_2.AdminAPI.Tests;

public class AuthControllerTests
{
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        // Arrange - Common setup for all tests
        _mockConfiguration = new Mock<IConfiguration>();
        
        // Mock JWT configuration
        _mockConfiguration.Setup(c => c["Jwt:Key"])
            .Returns("ThisIsASecretKeyForJwtTokenGenerationWithAtLeast32Characters");
        _mockConfiguration.Setup(c => c["Jwt:Issuer"])
            .Returns("TestIssuer");
        _mockConfiguration.Setup(c => c["Jwt:Audience"])
            .Returns("TestAudience");

        _controller = new AuthController(_mockConfiguration.Object);
    }

    [Fact]
    public void Login_WithValidCredentials_ReturnsOkResultWithToken()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "admin"
        };

        // Act
        var result = _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var response = Assert.IsType<LoginResponse>(okResult.Value);
        Assert.NotNull(response.Token);
        Assert.NotEmpty(response.Token);
        Assert.True(response.Expiration > DateTime.UtcNow);
        Assert.True(response.Expiration <= DateTime.UtcNow.AddHours(2).AddSeconds(5));
    }

    [Theory]
    [InlineData("admin", "wrongpassword")]
    [InlineData("wronguser", "admin")]
    [InlineData("wronguser", "wrongpassword")]
    [InlineData("", "")]
    [InlineData("admin", "")]
    [InlineData("", "admin")]
    public void Login_WithInvalidCredentials_ReturnsUnauthorized(string username, string password)
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = username,
            Password = password
        };

        // Act
        var result = _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result);
        Assert.NotNull(unauthorizedResult.Value);
    }

    [Fact]
    public void Login_WithNullRequest_ThrowsException()
    {
        // Arrange
        LoginRequest request = null;

        // Act & Assert
        Assert.Throws<NullReferenceException>(() => _controller.Login(request));
    }

    [Theory]
    [InlineData("Admin")]
    [InlineData("ADMIN")]
    [InlineData("AdMiN")]
    public void Login_WithDifferentCasing_ReturnsUnauthorized(string username)
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = username,
            Password = "admin"
        };

        // Act
        var result = _controller.Login(request);

        // Assert
        Assert.IsType<UnauthorizedObjectResult>(result);
    }

    [Fact]
    public void Login_GeneratedToken_ContainsCorrectClaims()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "admin"
        };

        // Act
        var result = _controller.Login(request);
        var okResult = result as OkObjectResult;
        var response = okResult.Value as LoginResponse;

        // Assert
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(response.Token);
        
        Assert.Contains(jwtToken.Claims, c => c.Type == ClaimTypes.Name && c.Value == "admin");
        Assert.Contains(jwtToken.Claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
    }

    [Fact]
    public void Login_GeneratedToken_HasCorrectExpiration()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "admin"
        };
        var beforeLogin = DateTime.UtcNow;

        // Act
        var result = _controller.Login(request);
        var afterLogin = DateTime.UtcNow;
        var okResult = result as OkObjectResult;
        var response = okResult.Value as LoginResponse;

        // Assert
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(response.Token);
        
        // Token should expire approximately 2 hours from now (with 10 second tolerance)
        var expectedExpiration = beforeLogin.AddHours(2).AddSeconds(-10);
        var expectedExpirationMax = afterLogin.AddHours(2).AddSeconds(10);
        
        Assert.True(jwtToken.ValidTo >= expectedExpiration, 
            $"Token expiration {jwtToken.ValidTo} should be >= {expectedExpiration}");
        Assert.True(jwtToken.ValidTo <= expectedExpirationMax, 
            $"Token expiration {jwtToken.ValidTo} should be <= {expectedExpirationMax}");
    }

    [Fact]
    public void Login_GeneratedToken_HasCorrectIssuerAndAudience()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "admin"
        };

        // Act
        var result = _controller.Login(request);
        var okResult = result as OkObjectResult;
        var response = okResult.Value as LoginResponse;

        // Assert
        var tokenHandler = new JwtSecurityTokenHandler();
        var jwtToken = tokenHandler.ReadJwtToken(response.Token);
        
        Assert.Equal("TestIssuer", jwtToken.Issuer);
        Assert.Contains("TestAudience", jwtToken.Audiences);
    }

    [Fact]
    public void Login_WithValidCredentials_TokenIsValidJwt()
    {
        // Arrange
        var request = new LoginRequest
        {
            Username = "admin",
            Password = "admin"
        };

        // Act
        var result = _controller.Login(request);
        var okResult = result as OkObjectResult;
        var response = okResult.Value as LoginResponse;

        // Assert
        var tokenHandler = new JwtSecurityTokenHandler();
        Assert.True(tokenHandler.CanReadToken(response.Token));
    }

}