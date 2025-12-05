using Assignment_2.Controllers;
using Assignment_2.Data;
using Assignment_2.Models;
using Assignment_2.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SimpleHashing.Net;
using Xunit;

namespace Assignment_2.Tests.Controllers;

public class LoginControllerTests : IDisposable
{
    private readonly McbaContext _context;
    private readonly LoginController _controller;
    private readonly ISimpleHash _simpleHash;

    public LoginControllerTests()
    {
        // Arrange
        _context = TestHelper.CreateInMemoryContext();
        TestHelper.SeedTestData(_context);
        
        _simpleHash = new SimpleHash();
        _controller = new LoginController(_context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = MockHttpContextFactory.CreateMockHttpContext()
            }
        };
    }
    
    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region Login

    [Fact]
    public void Login_Get_ReturnsViewResult()
    {
        // Act
        var result = _controller.Login();

        // Assert
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Login_Post_ValidCredentials_ReturnsOkStatusAndRedirectsToCustomerIndex()
    {
        // Arrange
        var loginID = "12345678";
        var password = "abc123";

        // Act
        var result = await _controller.Login(loginID, password);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.NotNull(redirectResult);
        Assert.Equal("Index", redirectResult.ActionName);
        Assert.Equal("Customer", redirectResult.ControllerName);
    }

    [Theory]
    [InlineData(null, "abc123")]
    [InlineData("", "abc123")]
    [InlineData("12345678", null)]
    [InlineData("12345678", "")]
    public async Task Login_Post_NullOrEmptyCredentials_ReturnsViewWithError(
        string loginID, string password)
    {
        // Act
        var result = await _controller.Login(loginID, password);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("LoginFailed"));
    }

    [Fact]
    public async Task Login_Post_InvalidLoginID_ReturnsViewWithError()
    {
        // Arrange
        var invalidLoginID = "99999999";
        var password = "abc123";

        // Act
        var result = await _controller.Login(invalidLoginID, password);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("LoginFailed"));
        
        var modelStateEntry = _controller.ModelState["LoginFailed"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Login failed", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task Login_Post_InvalidPassword_ReturnsViewWithError()
    {
        // Arrange
        var loginID = "12345678";
        var wrongPassword = "wrongpassword";

        // Act
        var result = await _controller.Login(loginID, wrongPassword);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("LoginFailed"));
    }

    [Theory]
    [InlineData("1234567", "abc123")] // 7 characters
    [InlineData("123456789", "abc123")] // 9 characters
    public async Task Login_Post_InvalidLoginIDLength_ReturnsViewWithError(
        string loginID, string password)
    {
        // Act
        var result = await _controller.Login(loginID, password);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
    }

    #endregion

    #region Logout Tests

    [Fact]
    public void Logout_ReturnsOkStatusAndRedirectsToHomeIndex()
    {
        // Act
        var result = _controller.Logout();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.NotNull(redirectResult);
        Assert.Equal("Index", redirectResult.ActionName);
        Assert.Equal("Home", redirectResult.ControllerName);
    }

    [Fact]
    public void Logout_ClearsSession()
    {
        // Arrange
        var session = _controller.HttpContext.Session;
        session.SetInt32("TestKey", 123);
        
        // Act
        _controller.Logout();

        // Assert
        Assert.Null(session.GetInt32("TestKey"));
    }

    #endregion
}