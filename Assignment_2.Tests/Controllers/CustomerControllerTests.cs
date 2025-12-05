using Assignment_2.Controllers;
using Assignment_2.Data;
using Assignment_2.Models;
using Assignment_2.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using SimpleHashing.Net;
using Xunit;
using Moq;


namespace Assignment_2.Tests.Controllers;

public class CustomerControllerTests : IDisposable
{
    private readonly McbaContext _context;
    private readonly CustomerController _controller;
    private const int TestCustomerID = 2100;
    private const int TestSavingsAccount = 4100;
    private const int TestCheckingAccount = 4101;

    public CustomerControllerTests()
    {
        // Arrange
        _context = TestHelper.CreateInMemoryContext();
        TestHelper.SeedTestData(_context);

        _controller = new CustomerController(_context)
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

    #region Deposit

    [Fact]
    public async Task Deposit_Get_ReturnsViewWithAccounts()
    {
        // Act
        var result = await _controller.Deposit();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Account>>(viewResult.Model);
        Assert.Equal(2, model.Count);
        Assert.Equal(TestSavingsAccount, model[0].AccountNumber);
        Assert.Equal(TestCheckingAccount, model[1].AccountNumber);
    }

    [Fact]
    public async Task DepositForm_Get_ValidAccountNumber_ReturnsViewWithAccount()
    {
        // Act
        var result = await _controller.DepositForm(TestSavingsAccount);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("_TransactionForm", viewResult.ViewName);
        var model = Assert.IsType<Account>(viewResult.Model);
        Assert.Equal(TestSavingsAccount, model.AccountNumber);
        Assert.Equal("Deposit", viewResult.ViewData["TransactionType"]);
    }

    [Fact]
    public async Task DepositForm_Get_InvalidAccountNumber_ReturnsNotFound()
    {
        // Act
        var result = await _controller.DepositForm(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(100.50)]
    [InlineData(0.01)]
    [InlineData(1000.00)]
    public async Task DepositForm_Post_ValidAmountAndComment_RedirectsToConfirmation(decimal amount)
    {
        // Arrange
        var comment = "Exactly thirty characters!!!!!";

        // Act
        var result = await _controller.DepositForm(TestSavingsAccount, amount, comment);

        //Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.DepositConfirmation), redirectResult.ActionName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    [InlineData(-100.50)]
    public async Task DepositForm_Post_NonPositiveAmount_ReturnsViewWithError(decimal amount)
    {
        // Arrange
        var comment = "Test deposit";

        // Act
        var result = await _controller.DepositForm(TestSavingsAccount, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("amount"));
        Assert.Contains("must be positive", _controller?.ModelState["amount"].Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData(100.123)]
    [InlineData(50.999)]
    [InlineData(0.001)]
    public async Task DepositForm_Post_MoreThanTwoDecimalPlaces_ReturnsViewWithError(decimal amount)
    {
        // Arrange
        var comment = "Test deposit";

        // Act
        var result = await _controller.DepositForm(TestSavingsAccount, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("amount"));
        Assert.Contains("cannot have more than 2 decimal places", _controller.ModelState["amount"].Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task DepositForm_Post_CommentExceeds30Characters_ReturnsViewWithError()
    {
        // Arrange
        var amount = 100.00m;
        var longComment = "This is a very long comment that exceeds thirty characters";

        // Act
        var result = await _controller.DepositForm(TestSavingsAccount, amount, longComment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("comment"));
        Assert.Contains("cannot exceed 30 characters", _controller.ModelState["comment"].Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task DepositConfirmation_Get_WithValidTempData_ReturnsViewWithAccount()
    {
        // Arrange
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["Amount"] = "100.00";
        _controller.TempData["Comment"] = "Test";

        // Act
        var result = await _controller.DepositConfirmation();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("_TransactionConfirmation", viewResult.ViewName);
        Assert.Equal(100.00m, viewResult.ViewData["Amount"]);
        Assert.Equal("Deposit", viewResult.ViewData["TransactionType"]);
    }

    [Fact]
    public async Task DepositConfirmation_Get_WithoutTempData_RedirectsToDeposit()
    {
        // Act
        var result = await _controller.DepositConfirmation();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Deposit), redirectResult.ActionName);
    }

    [Fact]
    public async Task ConfirmDeposit_Post_ValidDeposit_UpdatesBalanceAndCreatesTransaction()
    {
        // Arrange
        var initialBalance = 1000.00m;
        var depositAmount = 250.00m;
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["Amount"] = depositAmount.ToString("F2");
        _controller.TempData["Comment"] = "Test deposit";

        // Act
        var result = await _controller.ConfirmDeposit();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Index), redirectResult.ActionName);

        var account = await _context.Accounts.FindAsync(TestSavingsAccount);
        Assert.Equal(initialBalance + depositAmount, account.Balance);

        var transaction = _context.Transactions.FirstOrDefault(t =>
            t.AccountNumber == TestSavingsAccount &&
            t.TransactionType == "D");
        Assert.NotNull(transaction);
        Assert.Equal(depositAmount, transaction.Amount);
        Assert.Equal("Test deposit", transaction.Comment);
    }

    [Fact]
    public async Task ConfirmDeposit_Post_WithoutTempData_RedirectsToDeposit()
    {
        // Act
        var result = await _controller.ConfirmDeposit();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Deposit), redirectResult.ActionName);
    }

    [Fact]
    public void CancelDeposit_Post_ClearsTempDataAndRedirects()
    {
        // Arrange
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["Amount"] = "100.00";

        // Act
        var result = _controller.CancelDeposit();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Deposit), redirectResult.ActionName);
        Assert.Empty(_controller.TempData);
    }

    #endregion

    #region Withdraw

    [Fact]
    public async Task Withdraw_Get_ReturnsViewWithAccounts()
    {
        // Act
        var result = await _controller.Withdraw();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Account>>(viewResult.Model);
        Assert.Equal(2, model.Count);
        Assert.Equal(TestSavingsAccount, model[0].AccountNumber);
        Assert.Equal(TestCheckingAccount, model[1].AccountNumber);
    }

    [Fact]
    public async Task WithdrawForm_Get_ValidAccountNumber_ReturnsViewWithAccount()
    {
        // Act
        var result = await _controller.WithdrawForm(TestSavingsAccount);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("_TransactionForm", viewResult.ViewName);
        var model = Assert.IsType<Account>(viewResult.Model);
        Assert.Equal(TestSavingsAccount, model.AccountNumber);
        Assert.Equal("Withdraw", viewResult.ViewData["TransactionType"]);
    }

    [Fact]
    public async Task WithdrawForm_Get_InvalidAccountNumber_ReturnsNotFound()
    {
        // Act
        var result = await _controller.WithdrawForm(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(100.50)]
    [InlineData(0.01)]
    [InlineData(500.00)]
    public async Task WithdrawForm_Post_ValidAmount_RedirectsToConfirmation(decimal amount)
    {
        // Arrange
        var comment = "Test withdrawal";

        // Act
        var result = await _controller.WithdrawForm(TestSavingsAccount, amount, comment);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.WithdrawConfirmation), redirectResult.ActionName);
    }

    [Fact]
    public async Task WithdrawForm_Post_SavingsAccount_ExceedsBalance_ReturnsViewWithError()
    {
        // Arrange - Savings account has 1000.00
        var amount = 1001.00m;
        var comment = "Test withdrawal";

        // Act
        var result = await _controller.WithdrawForm(TestSavingsAccount, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("amount"));

        var modelStateEntry = _controller.ModelState["amount"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Insufficient funds", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task WithdrawForm_Post_CheckingAccount_WithinOverdraft_RedirectsToConfirmation()
    {
        // Arrange - Checking account has 500.00 + 500 (overdraft)
        var amount = 900.00m;
        var comment = "Test withdrawal";

        // Act
        var result = await _controller.WithdrawForm(TestCheckingAccount, amount, comment);

        // Assert
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task WithdrawForm_Post_CheckingAccount_ExceedsOverdraft_ReturnsViewWithError()
    {
        // Arrange - Checking account has 500.00 + 500 (overdraft)
        var amount = 1001.00m;
        var comment = "Test withdrawal";

        // Act
        var result = await _controller.WithdrawForm(TestCheckingAccount, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("amount"));

        var modelStateEntry = _controller.ModelState["amount"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Insufficient funds", modelStateEntry.Errors[0].ErrorMessage);
        Assert.Contains("including $500 overdraft", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task WithdrawForm_Post_FirstTwoWithdrawals_NoServiceFee()
    {
        // Arrange
        var amount = 100.00m;
        var comment = "First withdrawal";

        // Act
        var result = await _controller.WithdrawForm(TestSavingsAccount, amount, comment);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        var serviceFee = _controller.TempData["ServiceFee"];
        Assert.NotNull(serviceFee);
        Assert.Equal("0.00", serviceFee.ToString());
    }

    [Fact]
    public async Task WithdrawForm_Post_ThirdWithdrawal_HasServiceFee()
    {
        // Arrange
        var account = await _context.Accounts
            .Include(a => a.Transactions)
            .FirstAsync(a => a.AccountNumber == TestSavingsAccount);

        account.Transactions.Add(new Transaction
        {
            TransactionType = "W",
            AccountNumber = TestSavingsAccount,
            Amount = 50.00m,
            TransactionTimeUtc = DateTime.UtcNow.AddDays(-2)
        });

        account.Transactions.Add(new Transaction
        {
            TransactionType = "W",
            AccountNumber = TestSavingsAccount,
            Amount = 50.00m,
            TransactionTimeUtc = DateTime.UtcNow.AddDays(-1)
        });

        await _context.SaveChangesAsync();

        var amount = 100.00m;
        var comment = "Third withdrawal";

        // Act
        var result = await _controller.WithdrawForm(TestSavingsAccount, amount, comment);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        var serviceFee = _controller.TempData["ServiceFee"];
        Assert.NotNull(serviceFee);
        Assert.Equal("0.01", serviceFee.ToString());
    }

    [Fact]
    public async Task WithdrawConfirmation_Get_WithValidTempData_ReturnsViewWithAccount()
    {
        // Arrange
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["Amount"] = "100.00";
        _controller.TempData["Comment"] = "Test";
        _controller.TempData["ServiceFee"] = "0.00";
        _controller.TempData["FreeTransactions"] = 2;

        // Act
        var result = await _controller.WithdrawConfirmation();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("_TransactionConfirmation", viewResult.ViewName);
        Assert.Equal(100.00m, viewResult.ViewData["Amount"]);
        Assert.Equal("Withdraw", viewResult.ViewData["TransactionType"]);
    }

    [Fact]
    public async Task WithdrawConfirmation_Get_WithoutTempData_RedirectsToWithdraw()
    {
        // Act
        var result = await _controller.WithdrawConfirmation();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Withdraw), redirectResult.ActionName);
    }

    [Fact]
    public async Task ConfirmWithdraw_Post_WithServiceFee_CreatesServiceChargeTransaction()
    {
        // Arrange
        var withdrawAmount = 250.00m;
        var serviceFee = 0.01m;
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["Amount"] = withdrawAmount.ToString("F2");
        _controller.TempData["Comment"] = "Test withdrawal";
        _controller.TempData["ServiceFee"] = serviceFee.ToString("F2");

        // Act
        var result = await _controller.ConfirmWithdraw();

        // Assert
        var withdrawTransaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestSavingsAccount && t.TransactionType == "W");
        Assert.NotNull(withdrawTransaction);

        var serviceTransaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestSavingsAccount && t.TransactionType == "S");
        Assert.NotNull(serviceTransaction);
        Assert.Equal(serviceFee, serviceTransaction.Amount);
        Assert.Equal("ATM Withdrawal Fee", serviceTransaction.Comment);
    }

    [Fact]
    public async Task ConfirmWithdraw_Post_WithoutTempData_RedirectsToWithdraw()
    {
        // Act
        var result = await _controller.ConfirmWithdraw();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Withdraw), redirectResult.ActionName);
    }

    [Fact]
    public void CancelWithdraw_Post_ClearsTempDataAndRedirects()
    {
        // Arrange
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["Amount"] = "100.00";
        _controller.TempData["ServiceFee"] = "0.01";

        // Act
        var result = _controller.CancelWithdraw();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Withdraw), redirectResult.ActionName);
        Assert.Empty(_controller.TempData);
    }

    #endregion

    #region Transfer

    [Fact]
    public async Task Transfer_Get_ReturnsViewWithAccounts()
    {
        // Act
        var result = await _controller.Transfer();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Account>>(viewResult.Model);
        Assert.Equal(2, model.Count);
        Assert.Equal(TestSavingsAccount, model[0].AccountNumber);
        Assert.Equal(TestCheckingAccount, model[1].AccountNumber);
    }

    [Fact]
    public async Task TransferForm_Get_ValidAccountNumber_ReturnsViewWithAccount()
    {
        // Act
        var result = await _controller.TransferForm(TestSavingsAccount);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("_TransactionForm", viewResult.ViewName);
        var model = Assert.IsType<Account>(viewResult.Model);
        Assert.Equal(TestSavingsAccount, model.AccountNumber);
        Assert.Equal("Transfer", viewResult.ViewData["TransactionType"]);
    }

    [Fact]
    public async Task TransferForm_Get_InvalidAccountNumber_ReturnsNotFound()
    {
        // Act
        var result = await _controller.TransferForm(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(100.50)]
    [InlineData(0.01)]
    [InlineData(400.00)]
    public async Task TransferForm_Post_ValidTransferToOwnAccount_RedirectsToConfirmation(decimal amount)
    {
        // Arrange
        var comment = "Test transfer";

        // Act
        var result = await _controller.TransferForm(TestSavingsAccount, TestCheckingAccount, amount, comment);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.TransferConfirmation), redirectResult.ActionName);
    }

    [Fact]
    public async Task TransferForm_Post_SameAccount_ReturnsViewWithError()
    {
        // Arrange
        var amount = 100.00m;
        var comment = "Test transfer";

        // Act
        var result = await _controller.TransferForm(TestSavingsAccount, TestSavingsAccount, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("destinationAccountNumber"));

        var modelStateEntry = _controller.ModelState["destinationAccountNumber"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Cannot transfer to the same account", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task TransferForm_Post_NonExistentDestination_ReturnsViewWithError()
    {
        // Arrange
        var amount = 100.00m;
        var comment = "Test transfer";

        // Act
        var result = await _controller.TransferForm(TestSavingsAccount, 9999, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("destinationAccountNumber"));

        var modelStateEntry = _controller.ModelState["destinationAccountNumber"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Destination account does not exist", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task TransferForm_Post_ExceedsBalance_ReturnsViewWithError()
    {
        // Arrange - Savings account has 1000.00
        var amount = 1001.00m;
        var comment = "Test transfer";

        // Act
        var result = await _controller.TransferForm(TestSavingsAccount, TestCheckingAccount, amount, comment);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("amount"));

        var modelStateEntry = _controller.ModelState["amount"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Insufficient funds", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task TransferForm_Post_FirstTwoTransfers_NoServiceFee()
    {
        // Arrange
        var amount = 100.00m;
        var comment = "First transfer";

        // Act
        var result = await _controller.TransferForm(TestSavingsAccount, TestCheckingAccount, amount, comment);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        var serviceFee = _controller.TempData["ServiceFee"];
        Assert.NotNull(serviceFee);
        Assert.Equal("0.00", serviceFee.ToString());
    }

    [Fact]
    public async Task TransferForm_Post_ThirdTransfer_HasServiceFee()
    {
        // Arrange
        var account = await _context.Accounts
            .Include(a => a.Transactions)
            .FirstAsync(a => a.AccountNumber == TestSavingsAccount);

        account.Transactions.Add(new Transaction
        {
            TransactionType = "T",
            AccountNumber = TestSavingsAccount,
            DestinationAccountNumber = TestCheckingAccount,
            Amount = 50.00m,
            TransactionTimeUtc = DateTime.UtcNow.AddDays(-2)
        });

        account.Transactions.Add(new Transaction
        {
            TransactionType = "T",
            AccountNumber = TestSavingsAccount,
            DestinationAccountNumber = TestCheckingAccount,
            Amount = 50.00m,
            TransactionTimeUtc = DateTime.UtcNow.AddDays(-1)
        });

        await _context.SaveChangesAsync();

        var amount = 100.00m;
        var comment = "Third transfer";

        // Act
        var result = await _controller.TransferForm(TestSavingsAccount, TestCheckingAccount, amount, comment);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        var serviceFee = _controller.TempData["ServiceFee"];
        Assert.NotNull(serviceFee);
        Assert.Equal("0.05", serviceFee.ToString());
    }

    [Fact]
    public async Task TransferConfirmation_Get_WithValidTempData_ReturnsViewWithAccounts()
    {
        // Arrange
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["DestinationAccountNumber"] = TestCheckingAccount;
        _controller.TempData["Amount"] = "100.00";
        _controller.TempData["Comment"] = "Test";
        _controller.TempData["ServiceFee"] = "0.00";
        _controller.TempData["FreeTransactions"] = 2;

        // Act
        var result = await _controller.TransferConfirmation();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("_TransactionConfirmation", viewResult.ViewName);
        Assert.Equal(100.00m, viewResult.ViewData["Amount"]);
        Assert.Equal("Transfer", viewResult.ViewData["TransactionType"]);
    }

    [Fact]
    public async Task TransferConfirmation_Get_WithoutTempData_RedirectsToTransfer()
    {
        // Act
        var result = await _controller.TransferConfirmation();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Transfer), redirectResult.ActionName);
    }

    [Fact]
    public async Task ConfirmTransfer_Post_ValidTransfer_UpdatesBalancesAndCreatesTwoTransactions()
    {
        // Arrange
        var initialSourceBalance = 1000.00m;
        var initialDestBalance = 500.00m;
        var transferAmount = 250.00m;
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["DestinationAccountNumber"] = TestCheckingAccount;
        _controller.TempData["Amount"] = transferAmount.ToString("F2");
        _controller.TempData["Comment"] = "Test transfer";
        _controller.TempData["ServiceFee"] = "0.00";

        // Act
        var result = await _controller.ConfirmTransfer();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Index), redirectResult.ActionName);

        var sourceAccount = await _context.Accounts.FindAsync(TestSavingsAccount);
        var destAccount = await _context.Accounts.FindAsync(TestCheckingAccount);
        Assert.Equal(initialSourceBalance - transferAmount, sourceAccount.Balance);
        Assert.Equal(initialDestBalance + transferAmount, destAccount.Balance);

        var sourceTransaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestSavingsAccount && 
                                     t.TransactionType == "T" && 
                                     t.DestinationAccountNumber == TestCheckingAccount);
        Assert.NotNull(sourceTransaction);
        Assert.Equal(transferAmount, sourceTransaction.Amount);

        var destTransaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestCheckingAccount && 
                                     t.TransactionType == "T" && 
                                     t.DestinationAccountNumber == null);
        Assert.NotNull(destTransaction);
        Assert.Equal(transferAmount, destTransaction.Amount);
    }

    [Fact]
    public async Task ConfirmTransfer_Post_WithServiceFee_CreatesServiceChargeTransaction()
    {
        // Arrange
        var transferAmount = 250.00m;
        var serviceFee = 0.05m;
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["DestinationAccountNumber"] = TestCheckingAccount;
        _controller.TempData["Amount"] = transferAmount.ToString("F2");
        _controller.TempData["Comment"] = "Test transfer";
        _controller.TempData["ServiceFee"] = serviceFee.ToString("F2");

        // Act
        var result = await _controller.ConfirmTransfer();

        // Assert
        var serviceTransaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestSavingsAccount && t.TransactionType == "S");
        Assert.NotNull(serviceTransaction);
        Assert.Equal(serviceFee, serviceTransaction.Amount);
        Assert.Equal("Transfer Fee", serviceTransaction.Comment);
    }

    [Fact]
    public async Task ConfirmTransfer_Post_WithoutTempData_RedirectsToTransfer()
    {
        // Act
        var result = await _controller.ConfirmTransfer();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Transfer), redirectResult.ActionName);
    }

    [Fact]
    public void CancelTransfer_Post_ClearsTempDataAndRedirects()
    {
        // Arrange
        _controller.TempData["AccountNumber"] = TestSavingsAccount;
        _controller.TempData["DestinationAccountNumber"] = TestCheckingAccount;
        _controller.TempData["Amount"] = "100.00";
        _controller.TempData["ServiceFee"] = "0.05";

        // Act
        var result = _controller.CancelTransfer();

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.Transfer), redirectResult.ActionName);
        Assert.Empty(_controller.TempData);
    }

    #endregion

    #region My Statements

    [Fact]
    public async Task MyStatements_Get_ReturnsViewWithAccounts()
    {
        // Act
        var result = await _controller.MyStatements();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Account>>(viewResult.Model);
        Assert.Equal(2, model.Count);
    }

    [Fact]
    public async Task ViewStatements_Get_ValidAccountNumber_ReturnsViewWithPagedTransactions()
    {
        // Arrange - Add some transactions
        var account = await _context.Accounts
            .Include(a => a.Transactions)
            .FirstAsync(a => a.AccountNumber == TestSavingsAccount);

        for (int i = 0; i < 5; i++)
        {
            account.Transactions.Add(new Transaction
            {
                TransactionType = "D",
                AccountNumber = TestSavingsAccount,
                Amount = 100.00m,
                TransactionTimeUtc = DateTime.UtcNow.AddDays(-i)
            });
        }
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.ViewStatements(TestSavingsAccount, 1);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.NotNull(viewResult.Model);
        Assert.Equal(TestSavingsAccount, ((Account)viewResult.ViewData["Account"]).AccountNumber);
        Assert.NotNull(viewResult.ViewData["AvailableBalance"]);
    }

    [Fact]
    public async Task ViewStatements_Get_InvalidAccountNumber_ReturnsNotFound()
    {
        // Act
        var result = await _controller.ViewStatements(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task ViewStatements_Get_CheckingAccount_ShowsAvailableBalanceWithOverdraft()
    {
        // Act
        var result = await _controller.ViewStatements(TestCheckingAccount);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var availableBalance = (decimal)viewResult.ViewData["AvailableBalance"];
        Assert.Equal(1000.00m, availableBalance); // 500 balance + 500 overdraft
    }

    [Fact]
    public async Task ViewStatements_Get_SavingsAccount_ShowsAvailableBalanceWithoutOverdraft()
    {
        // Act
        var result = await _controller.ViewStatements(TestSavingsAccount);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var availableBalance = (decimal)viewResult.ViewData["AvailableBalance"];
        Assert.Equal(1000.00m, availableBalance);
    }

    [Fact]
    public async Task PrintStatements_Get_ValidAccountNumber_ReturnsViewWithAllTransactions()
    {
        // Arrange - Add transactions
        var account = await _context.Accounts
            .Include(a => a.Transactions)
            .FirstAsync(a => a.AccountNumber == TestSavingsAccount);

        for (int i = 0; i < 5; i++)
        {
            account.Transactions.Add(new Transaction
            {
                TransactionType = "D",
                AccountNumber = TestSavingsAccount,
                Amount = 100.00m,
                TransactionTimeUtc = DateTime.UtcNow.AddDays(-i)
            });
        }
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.PrintStatements(TestSavingsAccount);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Transaction>>(viewResult.Model);
        Assert.Equal(5, model.Count);
        Assert.Equal(TestSavingsAccount, ((Account)viewResult.ViewData["Account"]).AccountNumber);
    }

    [Fact]
    public async Task PrintStatements_Get_InvalidAccountNumber_ReturnsNotFound()
    {
        // Act
        var result = await _controller.PrintStatements(9999);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    #endregion

    #region My Profile

    [Fact]
    public async Task MyProfile_Get_ReturnsViewWithCustomer()
    {
        // Act
        var result = await _controller.MyProfile();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Customer>(viewResult.Model);
        Assert.Equal(TestCustomerID, model.CustomerID);
        Assert.Equal("Matthew Bolger", model.Name);
    }

    [Fact]
    public async Task EditProfile_Get_ReturnsViewWithCustomer()
    {
        // Act
        var result = await _controller.EditProfile();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Customer>(viewResult.Model);
        Assert.Equal(TestCustomerID, model.CustomerID);
    }

    [Fact]
    public async Task EditProfile_Post_ValidData_UpdatesCustomerAndRedirects()
    {
        // Arrange
        var updatedCustomer = new Customer
        {
            CustomerID = TestCustomerID,
            Name = "Updated Name",
            TFN = "111 222 333",
            Address = "456 New Street",
            City = "Sydney",
            State = "NSW",
            Postcode = "2000",
            Mobile = "0412 999 888"
        };

        // Act
        var result = await _controller.EditProfile(updatedCustomer);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.MyProfile), redirectResult.ActionName);

        var customer = await _context.Customers.FindAsync(TestCustomerID);
        Assert.Equal("Updated Name", customer.Name);
        Assert.Equal("111 222 333", customer.TFN);
        Assert.Equal("456 New Street", customer.Address);
        Assert.Equal("Sydney", customer.City);
        Assert.Equal("NSW", customer.State);
        Assert.Equal("2000", customer.Postcode);
        Assert.Equal("0412 999 888", customer.Mobile);
    }

    [Fact]
    public void ChangePassword_Get_ReturnsView()
    {
        // Act
        var result = _controller.ChangePassword();

        // Assert
        Assert.IsType<ViewResult>(result);
    }

    [Theory]
    [InlineData("abc123", "newpass123", "newpass123")]
    [InlineData("abc123", "securePassword!", "securePassword!")]
    public async Task ChangePassword_Post_ValidPasswords_UpdatesPasswordAndRedirects(
        string currentPassword, string newPassword, string confirmPassword)
    {
        // Act
        var result = await _controller.ChangePassword(currentPassword, newPassword, confirmPassword);

        // Assert
        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(CustomerController.MyProfile), redirectResult.ActionName);

        var login = await _context.Logins.FirstAsync(l => l.CustomerID == TestCustomerID);
        var simpleHash = new SimpleHash();
        Assert.True(simpleHash.Verify(newPassword, login.PasswordHash));
    }

    [Fact]
    public async Task ChangePassword_Post_IncorrectCurrentPassword_ReturnsViewWithError()
    {
        // Arrange
        var wrongCurrentPassword = "wrongpass";
        var newPassword = "newpass123";
        var confirmPassword = "newpass123";

        // Act
        var result = await _controller.ChangePassword(wrongCurrentPassword, newPassword, confirmPassword);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("currentPassword"));

        var modelStateEntry = _controller.ModelState["currentPassword"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Current password is incorrect", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Theory]
    [InlineData("", "newpass123", "newpass123")]
    [InlineData(null, "newpass123", "newpass123")]
    public async Task ChangePassword_Post_EmptyCurrentPassword_ReturnsViewWithError(
        string currentPassword, string newPassword, string confirmPassword)
    {
        // Act
        var result = await _controller.ChangePassword(currentPassword, newPassword, confirmPassword);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("currentPassword"));
    }

    [Theory]
    [InlineData("abc123", "", "")]
    [InlineData("abc123", null, null)]
    public async Task ChangePassword_Post_EmptyNewPassword_ReturnsViewWithError(
        string currentPassword, string newPassword, string confirmPassword)
    {
        // Act
        var result = await _controller.ChangePassword(currentPassword, newPassword, confirmPassword);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("newPassword"));
    }

    [Fact]
    public async Task ChangePassword_Post_ShortNewPassword_ReturnsViewWithError()
    {
        // Arrange
        var currentPassword = "abc123";
        var shortPassword = "short";
        var confirmPassword = "short";

        // Act
        var result = await _controller.ChangePassword(currentPassword, shortPassword, confirmPassword);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("newPassword"));

        var modelStateEntry = _controller.ModelState["newPassword"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("must be at least 8 characters", modelStateEntry.Errors[0].ErrorMessage);
    }

    [Fact]
    public async Task ChangePassword_Post_PasswordsDoNotMatch_ReturnsViewWithError()
    {
        // Arrange
        var currentPassword = "abc123";
        var newPassword = "newpass123";
        var confirmPassword = "differentpass";

        // Act
        var result = await _controller.ChangePassword(currentPassword, newPassword, confirmPassword);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.False(_controller.ModelState.IsValid);
        Assert.True(_controller.ModelState.ContainsKey("confirmPassword"));

        var modelStateEntry = _controller.ModelState["confirmPassword"];
        Assert.NotNull(modelStateEntry);
        Assert.Contains("Passwords do not match", modelStateEntry.Errors[0].ErrorMessage);
    }

    #endregion
}