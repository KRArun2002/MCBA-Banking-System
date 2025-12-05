using Assignment_2.Data;
using Assignment_2.Models;
using Assignment_2.Services;
using Assignment_2.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Assignment_2.Tests.Services;

public class BillPayBackgroundServiceTests : IDisposable
{
    private readonly McbaContext _context;
    private readonly ServiceProvider _serviceProvider;
    private const int TestCustomerID = 2100;
    private const int TestAccountNumber = 4100;
    private const int TestPayeeID = 1;

    public BillPayBackgroundServiceTests()
    {
        _context = TestHelper.CreateInMemoryContext();
        SeedTestData();

        var services = new ServiceCollection();
        services.AddSingleton<McbaContext>(_context);
        services.AddLogging();

        _serviceProvider = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _serviceProvider?.Dispose();
        _context?.Database.EnsureDeleted();
        _context?.Dispose();
    }

    private void SeedTestData()
    {
        var customer = new Customer
        {
            CustomerID = TestCustomerID,
            Name = "Test Customer",
            Address = "123 Test St",
            City = "Melbourne",
            State = "VIC",
            Postcode = "3000"
        };

        var account = new Account
        {
            AccountNumber = TestAccountNumber,
            AccountType = "S",
            CustomerID = TestCustomerID,
            Balance = 1000.00m
        };

        var payee = new Payee
        {
            PayeeID = TestPayeeID,
            Name = "Test Payee",
            Address = "456 Test St",
            City = "Melbourne",
            State = "VIC",
            Postcode = "3000",
            Phone = "(03) 9999 9999"
        };

        _context.Customers.Add(customer);
        _context.Accounts.Add(account);
        _context.Payees.Add(payee);
        _context.SaveChanges();
    }

    [Fact]
    public async Task ProcessBillPayments_DueBillPay_ProcessesSuccessfully()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestAccountNumber,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1),
            Period = "O"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var logger = new Mock<ILogger<BillPayBackgroundService>>();
        var service = new BillPayBackgroundService(_serviceProvider, logger.Object);

        // Act
        await InvokeProcessBillPayments(service);

        // Assert
        var account = await _context.Accounts.FindAsync(TestAccountNumber);
        Assert.Equal(900.00m, account.Balance);

        var transaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestAccountNumber && t.TransactionType == "B");
        Assert.NotNull(transaction);
        Assert.Equal("Bill payment to Test Payee", transaction.Comment);
        Assert.Equal(100.00m, transaction.Amount);

        var processedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.NotNull(processedBillPay.LastProcessedUtc);
        Assert.False(processedBillPay.HasFailed);
    }

    [Fact]
    public async Task ProcessBillPayments_InsufficientFunds_MarksAsFailed()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestAccountNumber,
            PayeeID = TestPayeeID,
            Amount = 1500.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1),
            Period = "O"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var logger = new Mock<ILogger<BillPayBackgroundService>>();
        var service = new BillPayBackgroundService(_serviceProvider, logger.Object);

        // Act
        await InvokeProcessBillPayments(service);

        // Assert
        var account = await _context.Accounts.FindAsync(TestAccountNumber);
        Assert.Equal(1000.00m, account.Balance);

        var processedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.True(processedBillPay.HasFailed);
        Assert.NotNull(processedBillPay.FailureReason);
        Assert.Contains("Insufficient funds", processedBillPay.FailureReason);
    }

    [Fact]
    public async Task ProcessBillPayments_BlockedBillPay_DoesNotProcess()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestAccountNumber,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1),
            Period = "O",
            IsBlocked = true
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var logger = new Mock<ILogger<BillPayBackgroundService>>();
        var service = new BillPayBackgroundService(_serviceProvider, logger.Object);

        // Act
        await InvokeProcessBillPayments(service);

        // Assert
        var account = await _context.Accounts.FindAsync(TestAccountNumber);
        Assert.Equal(1000.00m, account.Balance);

        var processedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.Null(processedBillPay.LastProcessedUtc);
    }

    [Fact]
    public async Task ProcessBillPayments_FutureBillPay_DoesNotProcess()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestAccountNumber,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddDays(1),
            Period = "O"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var logger = new Mock<ILogger<BillPayBackgroundService>>();
        var service = new BillPayBackgroundService(_serviceProvider, logger.Object);

        // Act
        await InvokeProcessBillPayments(service);

        // Assert
        var account = await _context.Accounts.FindAsync(TestAccountNumber);
        Assert.Equal(1000.00m, account.Balance);

        var processedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.Null(processedBillPay.LastProcessedUtc);
    }

    [Fact]
    public async Task ProcessBillPayments_WithServiceFee_CreatesServiceChargeTransaction()
    {
        // Arrange
        var account = await _context.Accounts
            .Include(a => a.Transactions)
            .FirstAsync(a => a.AccountNumber == TestAccountNumber);

        account.Transactions.Add(new Transaction
        {
            TransactionType = "W",
            AccountNumber = TestAccountNumber,
            Amount = 50.00m,
            TransactionTimeUtc = DateTime.UtcNow.AddDays(-2)
        });
        account.Transactions.Add(new Transaction
        {
            TransactionType = "W",
            AccountNumber = TestAccountNumber,
            Amount = 50.00m,
            TransactionTimeUtc = DateTime.UtcNow.AddDays(-1)
        });
        await _context.SaveChangesAsync();

        var billPay = new BillPay
        {
            AccountNumber = TestAccountNumber,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddMinutes(-1),
            Period = "O"
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var logger = new Mock<ILogger<BillPayBackgroundService>>();
        var service = new BillPayBackgroundService(_serviceProvider, logger.Object);

        // Act
        await InvokeProcessBillPayments(service);

        // Assert
        var updatedAccount = await _context.Accounts.FindAsync(TestAccountNumber);
        Assert.Equal(899.95m, updatedAccount.Balance);

        var serviceTransaction = await _context.Transactions
            .FirstOrDefaultAsync(t => t.AccountNumber == TestAccountNumber && t.TransactionType == "S");
        Assert.NotNull(serviceTransaction);
        Assert.Equal(0.05m, serviceTransaction.Amount);
        Assert.Equal("Bill Payment Fee", serviceTransaction.Comment);
    }

    [Fact]
    public async Task ProcessBillPayments_MonthlyBillPay_ProcessesMultipleTimes()
    {
        // Arrange
        var billPay = new BillPay
        {
            AccountNumber = TestAccountNumber,
            PayeeID = TestPayeeID,
            Amount = 100.00m,
            ScheduleTimeUtc = DateTime.UtcNow.AddMonths(-2),
            Period = "M",
            LastProcessedUtc = DateTime.UtcNow.AddMonths(-2)
        };
        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        var logger = new Mock<ILogger<BillPayBackgroundService>>();
        var service = new BillPayBackgroundService(_serviceProvider, logger.Object);

        // Act
        await InvokeProcessBillPayments(service);

        // Assert
        var account = await _context.Accounts.FindAsync(TestAccountNumber);
        Assert.Equal(900.00m, account.Balance);

        var processedBillPay = await _context.BillPays.FindAsync(billPay.BillPayID);
        Assert.NotNull(processedBillPay.LastProcessedUtc);

        var transactions = await _context.Transactions
            .Where(t => t.AccountNumber == TestAccountNumber && t.TransactionType == "B")
            .ToListAsync();
        Assert.Single(transactions);
    }

    private async Task InvokeProcessBillPayments(BillPayBackgroundService service)
    {
        var method = typeof(BillPayBackgroundService)
            .GetMethod("ProcessBillPayments",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        var task = (Task)method.Invoke(service, null);
        await task;
    }
}