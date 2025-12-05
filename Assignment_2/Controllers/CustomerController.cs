using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using X.PagedList.Extensions;
using Assignment_2.Data;
using Assignment_2.Models;
using Assignment_2.Utilities;
using Assignment_2.Filters;

namespace Assignment_2.Controllers
{
    [AuthorizationAttribute]
    public class CustomerController : Controller
    {
        private readonly McbaContext _context;
        private int CustomerID => HttpContext.Session.GetInt32(nameof(Customer.CustomerID)).Value;

        public CustomerController(McbaContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var customer = await _context.Customers
                .Include(c => c.Accounts)
                .FirstOrDefaultAsync(c => c.CustomerID == CustomerID);

            return View(customer);
        }

        #region Deposit

        public async Task<IActionResult> Deposit()
        {
            var accounts = await _context.Accounts
                .Where(a => a.CustomerID == CustomerID)
                .ToListAsync();

            return View(accounts);
        }

        public async Task<IActionResult> DepositForm(int id)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            ViewBag.TransactionType = "Deposit";
            return View("_TransactionForm", account);
        }

        [HttpPost]
        public async Task<IActionResult> DepositForm(int id, decimal amount, string comment)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            if (amount <= 0)
                ModelState.AddModelError(nameof(amount), "Amount must be positive.");
            else if (amount.HasMoreThanTwoDecimalPlaces())
                ModelState.AddModelError(nameof(amount), "Amount cannot have more than 2 decimal places.");

            if (!string.IsNullOrEmpty(comment) && comment.Length > 30)
                ModelState.AddModelError(nameof(comment), "Comment cannot exceed 30 characters.");

            if (!ModelState.IsValid)
            {
                ViewBag.Amount = amount;
                ViewBag.Comment = comment;
                ViewBag.TransactionType = "Deposit";
                return View("_TransactionForm", account);
            }

            TempData["AccountNumber"] = id;
            TempData["Amount"] = amount.ToString("F2");
            TempData["Comment"] = comment;

            return RedirectToAction(nameof(DepositConfirmation));
        }

        public async Task<IActionResult> DepositConfirmation()
        {
            if (TempData["AccountNumber"] == null)
                return RedirectToAction(nameof(Deposit));

            var accountNumber = (int)TempData["AccountNumber"];
            var amount = decimal.Parse(TempData["Amount"].ToString());
            var comment = TempData["Comment"]?.ToString();

            TempData.Keep();

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            ViewBag.TransactionType = "Deposit";
            ViewBag.Amount = amount;
            ViewBag.Comment = comment;

            return View("_TransactionConfirmation", account);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmDeposit()
        {
            if (TempData["AccountNumber"] == null)
                return RedirectToAction(nameof(Deposit));

            var accountNumber = (int)TempData["AccountNumber"];
            var amount = decimal.Parse(TempData["Amount"].ToString());
            var comment = TempData["Comment"]?.ToString();

            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            account.Balance += amount;
            account.Transactions.Add(new Transaction
            {
                TransactionType = "D",
                AccountNumber = accountNumber,
                Amount = amount,
                Comment = comment,
                TransactionTimeUtc = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Deposit of {amount:C} completed successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult CancelDeposit()
        {
            TempData.Clear();
            return RedirectToAction(nameof(Deposit));
        }

        #endregion

        #region Withdraw

        public async Task<IActionResult> Withdraw()
        {
            var accounts = await _context.Accounts
                .Where(a => a.CustomerID == CustomerID)
                .ToListAsync();

            return View(accounts);
        }

        public async Task<IActionResult> WithdrawForm(int id)
        {
            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            ViewBag.TransactionType = "Withdraw";
            return View("_TransactionForm", account);
        }

        [HttpPost]
        public async Task<IActionResult> WithdrawForm(int id, decimal amount, string comment)
        {
            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            // Validation
            if (amount <= 0)
                ModelState.AddModelError(nameof(amount), "Amount must be positive.");
            else if (amount.HasMoreThanTwoDecimalPlaces())
                ModelState.AddModelError(nameof(amount), "Amount cannot have more than 2 decimal places.");

            if (!string.IsNullOrEmpty(comment) && comment.Length > 30)
                ModelState.AddModelError(nameof(comment), "Comment cannot exceed 30 characters.");

            // Check balance limits
            var (serviceFee, freeTransactions) = CalculateTransactionFees(account, "W");
            var totalDebit = amount + serviceFee;
            var minBalance = account.AccountType == "C" ? -500 : 0;

            if (account.Balance - totalDebit < minBalance)
            {
                var overdraftText = account.AccountType == "C" ? " (including $500 overdraft)" : "";
                ModelState.AddModelError(nameof(amount),
                    $"Insufficient funds. Available balance{overdraftText}: {(account.Balance - minBalance):C}");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Amount = amount;
                ViewBag.Comment = comment;
                ViewBag.TransactionType = "Withdraw";
                return View("_TransactionForm", account);
            }

            TempData["AccountNumber"] = id;
            TempData["Amount"] = amount.ToString("F2");
            TempData["Comment"] = comment;
            TempData["ServiceFee"] = serviceFee.ToString("F2");
            TempData["FreeTransactions"] = freeTransactions;

            return RedirectToAction(nameof(WithdrawConfirmation));
        }

        public async Task<IActionResult> WithdrawConfirmation()
        {
            if (TempData["AccountNumber"] == null)
                return RedirectToAction(nameof(Withdraw));

            var accountNumber = (int)TempData["AccountNumber"];
            var amount = decimal.Parse(TempData["Amount"].ToString());
            var comment = TempData["Comment"]?.ToString();
            var serviceFee = decimal.Parse(TempData["ServiceFee"].ToString());
            var freeTransactions = TempData["FreeTransactions"];

            TempData.Keep();

            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            ViewBag.TransactionType = "Withdraw";
            ViewBag.Amount = amount;
            ViewBag.Comment = comment;
            ViewBag.ServiceFee = serviceFee;
            ViewBag.FreeTransactions = freeTransactions;

            return View("_TransactionConfirmation", account);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmWithdraw()
        {
            if (TempData["AccountNumber"] == null)
                return RedirectToAction(nameof(Withdraw));

            var accountNumber = (int)TempData["AccountNumber"];
            var amount = decimal.Parse(TempData["Amount"].ToString());
            var comment = TempData["Comment"]?.ToString();
            var serviceFee = decimal.Parse(TempData["ServiceFee"].ToString());

            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            // Add withdraw transaction
            account.Balance -= amount;
            account.Transactions.Add(new Transaction
            {
                TransactionType = "W",
                AccountNumber = accountNumber,
                Amount = amount,
                Comment = comment,
                TransactionTimeUtc = DateTime.UtcNow
            });

            // Add service charge if applicable
            if (serviceFee > 0)
            {
                account.Balance -= serviceFee;
                account.Transactions.Add(new Transaction
                {
                    TransactionType = "S",
                    AccountNumber = accountNumber,
                    Amount = serviceFee,
                    Comment = "ATM Withdrawal Fee",
                    TransactionTimeUtc = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Withdrawal of {amount:C} completed successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult CancelWithdraw()
        {
            TempData.Clear();
            return RedirectToAction(nameof(Withdraw));
        }

        #endregion

        #region Transfer

        public async Task<IActionResult> Transfer()
        {
            var accounts = await _context.Accounts
                .Where(a => a.CustomerID == CustomerID)
                .ToListAsync();

            return View(accounts);
        }

        public async Task<IActionResult> TransferForm(int id)
        {
            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            ViewBag.TransactionType = "Transfer";
            return View("_TransactionForm", account);
        }

        [HttpPost]
        public async Task<IActionResult> TransferForm(int id, int destinationAccountNumber, decimal amount, string comment)
        {
            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            // Validation
            if (amount <= 0)
                ModelState.AddModelError(nameof(amount), "Amount must be positive.");
            else if (amount.HasMoreThanTwoDecimalPlaces())
                ModelState.AddModelError(nameof(amount), "Amount cannot have more than 2 decimal places.");

            if (!string.IsNullOrEmpty(comment) && comment.Length > 30)
                ModelState.AddModelError(nameof(comment), "Comment cannot exceed 30 characters.");

            // Validate destination account
            if (destinationAccountNumber == id)
                ModelState.AddModelError(nameof(destinationAccountNumber), "Cannot transfer to the same account.");

            var destinationAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == destinationAccountNumber);

            if (destinationAccount == null)
                ModelState.AddModelError(nameof(destinationAccountNumber), "Destination account does not exist.");

            // Check balance limits
            var (serviceFee, freeTransactions) = CalculateTransactionFees(account, "T");
            var totalDebit = amount + serviceFee;
            var minBalance = account.AccountType == "C" ? -500 : 0;

            if (account.Balance - totalDebit < minBalance)
            {
                var overdraftText = account.AccountType == "C" ? " (including $500 overdraft)" : "";
                ModelState.AddModelError(nameof(amount),
                    $"Insufficient funds. Available balance{overdraftText}: {(account.Balance - minBalance):C}");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Amount = amount;
                ViewBag.Comment = comment;
                ViewBag.DestinationAccountNumber = destinationAccountNumber;
                ViewBag.TransactionType = "Transfer";
                return View("_TransactionForm", account);
            }

            TempData["AccountNumber"] = id;
            TempData["DestinationAccountNumber"] = destinationAccountNumber;
            TempData["Amount"] = amount.ToString("F2");
            TempData["Comment"] = comment;
            TempData["ServiceFee"] = serviceFee.ToString("F2");
            TempData["FreeTransactions"] = freeTransactions;


            return RedirectToAction(nameof(TransferConfirmation));
        }

        public async Task<IActionResult> TransferConfirmation()
        {
            if (TempData["AccountNumber"] == null)
                return RedirectToAction(nameof(Transfer));

            var accountNumber = (int)TempData["AccountNumber"];
            var destinationAccountNumber = (int)TempData["DestinationAccountNumber"];
            var amount = decimal.Parse(TempData["Amount"].ToString());
            var comment = TempData["Comment"]?.ToString();
            var serviceFee = decimal.Parse(TempData["ServiceFee"].ToString());
            var freeTransactions = TempData["FreeTransactions"];


            TempData.Keep();

            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == CustomerID);

            var destinationAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == destinationAccountNumber);

            if (account == null || destinationAccount == null)
                return NotFound();

            ViewBag.TransactionType = "Transfer";
            ViewBag.Amount = amount;
            ViewBag.Comment = comment;
            ViewBag.DestinationAccount = destinationAccount;
            ViewBag.ServiceFee = serviceFee;
            ViewBag.FreeTransactions = freeTransactions;

            return View("_TransactionConfirmation", account);
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmTransfer()
        {
            if (TempData["AccountNumber"] == null)
                return RedirectToAction(nameof(Transfer));

            var accountNumber = (int)TempData["AccountNumber"];
            var destinationAccountNumber = (int)TempData["DestinationAccountNumber"];
            var amount = decimal.Parse(TempData["Amount"].ToString());
            var comment = TempData["Comment"]?.ToString();
            var serviceFee = decimal.Parse(TempData["ServiceFee"].ToString());

            var account = await _context.Accounts
                .Include(a => a.Transactions)
                .FirstOrDefaultAsync(a => a.AccountNumber == accountNumber && a.CustomerID == CustomerID);

            var destinationAccount = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == destinationAccountNumber);

            if (account == null || destinationAccount == null)
                return NotFound();

            // Transaction 1: Debit from source account (with destination)
            account.Balance -= amount;
            account.Transactions.Add(new Transaction
            {
                TransactionType = "T",
                AccountNumber = accountNumber,
                DestinationAccountNumber = destinationAccountNumber,
                Amount = amount,
                Comment = comment,
                TransactionTimeUtc = DateTime.UtcNow
            });

            // Transaction 2: Credit to destination account (DestinationAccountNumber is NULL)
            destinationAccount.Balance += amount;
            destinationAccount.Transactions.Add(new Transaction
            {
                TransactionType = "T",
                AccountNumber = destinationAccountNumber,
                DestinationAccountNumber = null,
                Amount = amount,
                Comment = comment,
                TransactionTimeUtc = DateTime.UtcNow
            });

            // Add service charge if applicable (separate transaction with type 'S')
            if (serviceFee > 0)
            {
                account.Balance -= serviceFee;
                account.Transactions.Add(new Transaction
                {
                    TransactionType = "S",
                    AccountNumber = accountNumber,
                    Amount = serviceFee,
                    Comment = "Transfer Fee",
                    TransactionTimeUtc = DateTime.UtcNow
                });
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Transfer of {amount:C} completed successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult CancelTransfer()
        {
            TempData.Clear();
            return RedirectToAction(nameof(Transfer));
        }

        #endregion

        #region My Statements

        public async Task<IActionResult> MyStatements()
        {
            var accounts = await _context.Accounts
                .Where(a => a.CustomerID == CustomerID)
                .ToListAsync();

            return View(accounts);
        }

        public async Task<IActionResult> ViewStatements(int id, int page = 1)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            // Page the transactions, maximum of 4 per page
            const int pageSize = 4;
            var pagedTransactions = _context.Transactions
                .Where(t => t.AccountNumber == id)
                .OrderByDescending(t => t.TransactionTimeUtc)
                .ToPagedList(page, pageSize);

            ViewBag.Account = account;
            ViewBag.AvailableBalance = GetAvailableBalance(account);

            return View(pagedTransactions);
        }

        public async Task<IActionResult> PrintStatements(int id)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.AccountNumber == id && a.CustomerID == CustomerID);

            if (account == null)
                return NotFound();

            var transactions = await _context.Transactions
                .Where(t => t.AccountNumber == id)
                .OrderByDescending(t => t.TransactionTimeUtc)
                .ToListAsync();

            ViewBag.Account = account;
            ViewBag.AvailableBalance = GetAvailableBalance(account);

            return View(transactions);
        }

        #endregion

        #region My Profile

        public async Task<IActionResult> MyProfile()
        {
            var customer = await _context.Customers
                .Include(c => c.Login)
                .FirstOrDefaultAsync(c => c.CustomerID == CustomerID);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        public async Task<IActionResult> EditProfile()
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerID == CustomerID);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        [HttpPost]
        public async Task<IActionResult> EditProfile(Customer customer)
        {
            if (customer.CustomerID != CustomerID)
                return Forbid();

            // Remove fields we don't want to validate/update
            ModelState.Remove(nameof(Customer.Login));
            ModelState.Remove(nameof(Customer.Accounts));

            if (!ModelState.IsValid)
                return View(customer);

            var existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerID == CustomerID);

            if (existingCustomer == null)
                return NotFound();

            // Update only the editable fields
            existingCustomer.Name = customer.Name;
            existingCustomer.TFN = customer.TFN;
            existingCustomer.Address = customer.Address;
            existingCustomer.City = customer.City;
            existingCustomer.State = customer.State;
            existingCustomer.Postcode = customer.Postcode;
            existingCustomer.Mobile = customer.Mobile;

            await _context.SaveChangesAsync();

            // Update session name if changed
            HttpContext.Session.SetString(nameof(Customer.Name), existingCustomer.Name);

            TempData["SuccessMessage"] = "Profile updated successfully.";
            return RedirectToAction(nameof(MyProfile));
        }

        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var login = await _context.Logins
                .FirstOrDefaultAsync(l => l.CustomerID == CustomerID);

            if (login == null)
                return NotFound();

            // Validation
            if (string.IsNullOrEmpty(currentPassword))
                ModelState.AddModelError(nameof(currentPassword), "Current password is required.");

            if (string.IsNullOrEmpty(newPassword))
                ModelState.AddModelError(nameof(newPassword), "New password is required.");
            else if (newPassword.Length < 8)
                ModelState.AddModelError(nameof(newPassword), "Password must be at least 8 characters long.");

            if (string.IsNullOrEmpty(confirmPassword))
                ModelState.AddModelError(nameof(confirmPassword), "Please confirm your new password.");
            else if (newPassword != confirmPassword)
                ModelState.AddModelError(nameof(confirmPassword), "Passwords do not match.");

            // Verify current password
            if (!string.IsNullOrEmpty(currentPassword))
            {
                var simpleHash = new SimpleHashing.Net.SimpleHash();
                if (!simpleHash.Verify(currentPassword, login.PasswordHash))
                {
                    ModelState.AddModelError(nameof(currentPassword), "Current password is incorrect.");
                }
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CurrentPassword = currentPassword;
                ViewBag.NewPassword = newPassword;
                ViewBag.ConfirmPassword = confirmPassword;
                return View();
            }

            // Update password
            var simpleHashNew = new SimpleHashing.Net.SimpleHash();
            login.PasswordHash = simpleHashNew.Compute(newPassword);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Password changed successfully.";
            return RedirectToAction(nameof(MyProfile));
        }

        #endregion


        #region Helper Methods

        private (decimal serviceFee, int freeTransactionsRemaining) CalculateTransactionFees(Account account, string transactionType)
        {
            // Get transaction count (exclude deposits and incoming transfers)
            var chargeableTransactions = account.Transactions
                .Count(t => t.TransactionType != "D" &&
                        !(t.TransactionType == "T" && t.DestinationAccountNumber == null));

            var freeTransactionsRemaining = Math.Max(0, 2 - chargeableTransactions);

            // First 2 transactions are free
            var serviceFee = chargeableTransactions < 2 ? 0 :
                            (transactionType == "W" ? 0.01m : 0.05m);

            return (serviceFee, freeTransactionsRemaining);
        }
        
        private decimal GetAvailableBalance(Account account)
        {
            return account.AccountType == "C" ? account.Balance + 500 : account.Balance;
        }

        #endregion
    }
}