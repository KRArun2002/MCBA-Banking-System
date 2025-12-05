using Assignment_2.Controllers;
using Assignment_2.Data;
using Assignment_2.Models;
using Assignment_2.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace Assignment_2.Tests.Controllers;

public class BillPayControllerTests : IDisposable
{
    private readonly McbaContext _context;
    private readonly BillPayController _controller;

    private const int TestCustomerID = 2100;
    private const int TestSavingsAccount = 4100;
    private const int TestCheckingAccount = 4101;
    private const int TestPayeeID = 1;

    public BillPayControllerTests()
    {
        // Arrange
        _context = TestHelper.CreateInMemoryContext();
        TestHelper.SeedTestData(_context);

        _controller = new BillPayController(_context)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = MockHttpContextFactory.CreateMockHttpContext()
            }
        };

        // Set customer session
        _controller.HttpContext.Session.SetInt32("CustomerID", TestCustomerID);
        _controller.HttpContext.Session.SetString("Name", "Matthew Bolger");

        // Set TempData
        var tempData = new TempDataDictionary(
            _controller.HttpContext,
            Mock.Of<ITempDataProvider>()
        );
        _controller.TempData = tempData;
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_Get_ReturnsViewWithBillPays()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<BillPay>>(viewResult.Model);
        Assert.Single(model);
        Assert.Equal(TestSavingsAccount, model[0].AccountNumber);
    }

    [Fact]
    public async Task Index_Get_ReturnsOnlyCustomerBillPays()
    {
        // Arrange - Add bill pay for test customer
        var billPay1 = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M"
        };
        _context.BillPays.Add(billPay1);

        // Add another customer and their bill pay
        var otherCustomer = new Customer
        {
            CustomerID = 2200,
            Name = "Other Customer",
            Address = "456 Other St",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000"
        };
        var otherAccount = new Account
        {
            AccountNumber = 4200,
            AccountType = "S",
            CustomerID = 2200,
            Balance = 1000.00m
        };
        var billPay2 = new BillPay
        {
            AccountNumber = 4200,
            PayeeID = TestPayeeID,
            Amount = 200.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M"
        };

        _context.Customers.Add(otherCustomer);
        _context.Accounts.Add(otherAccount);
        _context.BillPays.Add(billPay2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<BillPay>>(viewResult.Model);
        Assert.Single(model);
        Assert.Equal(TestSavingsAccount, model[0].AccountNumber);
    }

    [Fact]
    public async Task Index_Get_EmptyList_WhenNoBillPays()
    {
        // Act
        var result = await _controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<BillPay>>(viewResult.Model);
        Assert.Empty(model);
    }

    #endregion

    #region Create Tests

    [Fact]
    public async Task Create_Get_ReturnsViewWithAccountsAndPayees()
    {
        // Act
        var result = await _controller.Create();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.NotNull(viewResult.ViewData["Accounts"]);
        Assert.NotNull(viewResult.ViewData["Payees"]);

        var accounts = viewResult.ViewData["Accounts"] as SelectList;
        var payees = viewResult.ViewData["Payees"] as SelectList;

        Assert.NotNull(accounts);
        Assert.NotNull(payees);
        Assert.Equal(2, accounts.Count());
        Assert.Single(payees);
    }

    [Theory]
    [InlineData("M")]
    [InlineData("O")]
    public async Task Create_Post_ValidBillPay_RedirectsToIndex(string period)
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = period
        };

        // Act
        var result = await _controller.Create(billPay);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        var savedBillPay = await _context.BillPays.FirstOrDefaultAsync();
        Assert.NotNull(savedBillPay);
        Assert.Equal(period, savedBillPay.Period);
    }

    [Fact]
    public async Task Create_Post_PastScheduleTime_ReturnsViewWithError()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(-1),
            Period = "M"
        };

        // Act
        var result = await _controller.Create(billPay);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("ScheduleTimeUtc"));

        var modelStateEntry = _controller.ModelState["ScheduleTimeUtc"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("must be in the future", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task Create_Post_InvalidAccount_ReturnsViewWithError()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = 9999,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M"
        };

        // Act
        var result = await _controller.Create(billPay);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("AccountNumber"));

        var modelStateEntry = _controller.ModelState["AccountNumber"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Invalid account", modelStateEntry.Errors[0].ErrorMessage);
    }

    #endregion

    #region Cancel Tests

    [Fact]
    public async Task Cancel_Post_ValidBillPay_RemovesAndRedirects()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Cancel(billPay.BillPayID);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BillPayController.Index), redirectResult.ActionName);

        var deletedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.Null(deletedBillPay);
    }

    [Fact]
    public async Task Cancel_Post_NonExistentBillPay_ReturnsNotFound()
    {
        // Act
        var result = await _controller.Cancel(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }
    
    #endregion

    #region Retry Tests

    [Fact]
    public async Task Retry_Post_FailedBillPay_ClearsFailureStatus()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M",
            HasFailed = true,
            FailureReason = "Insufficient funds"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Retry(billPay.BillPayID);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BillPayController.Index), redirectResult.ActionName);

        var updatedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.NotNull(updatedBillPay);
        Assert.False(updatedBillPay.HasFailed);
        Assert.Null(updatedBillPay.FailureReason);
    }

    [Fact]
    public async Task Retry_Post_NonExistentBillPay_ReturnsNotFound()
    {
        // Act
        var result = await _controller.Retry(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    #endregion

    #region ModifySchedule Tests

    [Fact]
    public async Task ModifySchedule_Post_ValidFutureTime_UpdatesSchedule()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M",
            HasFailed = true,
            FailureReason = "Insufficient funds"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var newScheduleTime = DateTime.UtcNow.AddDays(2);

        // Act
        var result = await _controller.ModifySchedule(billPay.BillPayID, newScheduleTime);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BillPayController.Index), redirectResult.ActionName);

        var updatedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.NotNull(updatedBillPay);
        Assert.Equal(newScheduleTime, updatedBillPay.ScheduleTimeUtc);
        Assert.False(updatedBillPay.HasFailed);
        Assert.Null(updatedBillPay.FailureReason);
    }

    [Fact]
    public async Task ModifySchedule_Post_PastTime_SetsErrorMessage()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestSavingsAccount,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "M"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var pastTime = DateTime.UtcNow.AddDays(-1);

        // Act
        var result = await _controller.ModifySchedule(billPay.BillPayID, pastTime);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.NotNull(_controller.TempData["ErrorMessage"]);
    }

    [Fact]
    public async Task ModifySchedule_Post_NonExistentBillPay_ReturnsNotFound()
    {
        // Act
        var result = await _controller.ModifySchedule(9999, DateTime.UtcNow.AddDays(1));

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    #endregion
}