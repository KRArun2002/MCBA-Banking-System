using Assignment_2.Data;
using Assignment_2.Models;
using Microsoft.EntityFrameworkCore;

namespace Assignment_2.Services;

public class BillPayBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<BillPayBackgroundService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

    public BillPayBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<BillPayBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("BillPay Background Service is starting.");

        // Process any overdue payments immediately on startup
        await ProcessBillPayments();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBillPayments();
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing bill payments.");
                await Task.Delay(_checkInterval, stoppingToken);
            }
        }
    }

    private async Task ProcessBillPayments()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<McbaContext>();

        var now = DateTime.Now;

        var dueBillPays = await context.BillPays
            .Include(b => b.Account)
            .Include(b => b.Payee)
            .Where(b => !b.IsBlocked && 
                       b.ScheduleTimeUtc <= now &&
                       (!b.LastProcessedUtc.HasValue || 
                        (b.Period == "M" && b.LastProcessedUtc.Value.AddMonths(1) <= now)))
            .ToListAsync();

        foreach (var billPay in dueBillPays)
        {
            try
            {
                ProcessSingleBillPay(context, billPay);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing BillPay {billPay.BillPayID}");
            }
        }

        if (dueBillPays.Any())
        {
            await context.SaveChangesAsync();
        }
    }

    private void ProcessSingleBillPay(McbaContext context, BillPay billPay)
    {
        var account = billPay.Account;

        // Calculate service fee
        var chargeableTransactions = account.Transactions
            .Count(t => t.TransactionType != "D" &&
                       !(t.TransactionType == "T" && t.DestinationAccountNumber == null));

        var serviceFee = chargeableTransactions < 2 ? 0 : 0.05m;
        var totalAmount = billPay.Amount + serviceFee;

        // Check minimum balance
        var minBalance = account.AccountType == "C" ? -500 : 0;

        if (account.Balance - totalAmount < minBalance)
        {
            // Payment failed due to insufficient funds
            billPay.HasFailed = true;
            billPay.FailureReason = $"Insufficient funds. Available: {(account.Balance - minBalance):C}, Required: {totalAmount:C}";
            _logger.LogWarning($"BillPay {billPay.BillPayID} failed: Insufficient funds");
            return;
        }

        // Process payment
        account.Balance -= billPay.Amount;
        account.Transactions.Add(new Transaction
        {
            TransactionType = "B",
            AccountNumber = account.AccountNumber,
            Amount = billPay.Amount,
            Comment = $"Bill payment to {billPay.Payee.Name}",
            TransactionTimeUtc = DateTime.UtcNow
        });

        // Add service charge if applicable
        if (serviceFee > 0)
        {
            account.Balance -= serviceFee;
            account.Transactions.Add(new Transaction
            {
                TransactionType = "S",
                AccountNumber = account.AccountNumber,
                Amount = serviceFee,
                Comment = "Bill Payment Fee",
                TransactionTimeUtc = DateTime.UtcNow
            });
        }

        // Update bill pay status
        billPay.LastProcessedUtc = DateTime.UtcNow;
        billPay.HasFailed = false;
        billPay.FailureReason = null;

        _logger.LogInformation($"Successfully processed BillPay {billPay.BillPayID} for ${billPay.Amount}");
    }
}