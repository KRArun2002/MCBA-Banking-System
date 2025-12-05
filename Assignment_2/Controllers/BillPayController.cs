using Assignment_2.Data;
using Assignment_2.Filters;
using Assignment_2.Models;
using Assignment_2.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Assignment_2.Controllers;

[AuthorizationAttribute]
public class BillPayController : Controller
{
    private readonly McbaContext _context;
    private int CustomerID => HttpContext.Session.GetInt32(nameof(Customer.CustomerID)).Value;

    public BillPayController(McbaContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var billPays = await _context.BillPays
            .Include(b => b.Account)
            .Include(b => b.Payee)
            .Where(b => b.Account.CustomerID == CustomerID)
            .OrderBy(b => b.ScheduleTimeUtc)
            .ToListAsync();

        return View(billPays);
    }

    public async Task<IActionResult> Create()
    {
        var accounts = await _context.Accounts
            .Where(a => a.CustomerID == CustomerID)
            .ToListAsync();

        var payees = await _context.Payees.ToListAsync();

        ViewBag.Accounts = new SelectList(accounts, "AccountNumber", "AccountNumber");
        ViewBag.Payees = new SelectList(payees, "PayeeID", "Name");

        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(BillPay billPay)
    {
        // Verify account belongs to customer
        var account = await _context.Accounts
            .FirstOrDefaultAsync(a => a.AccountNumber == billPay.AccountNumber && 
                                     a.CustomerID == CustomerID);

        if (account == null)
        {
            ModelState.AddModelError("AccountNumber", "Invalid account selected.");
        }

        // Validate amount
        if (billPay.Amount <= 0)
        {
            ModelState.AddModelError(nameof(billPay.Amount), "Amount must be positive.");
        }

        if (billPay.Amount.HasMoreThanTwoDecimalPlaces())
        {
            ModelState.AddModelError(nameof(billPay.Amount), "Amount cannot have more than 2 decimal places.");
        }

        // Validate schedule time
        if (billPay.ScheduleTimeUtc <= DateTime.UtcNow)
        {
            ModelState.AddModelError(nameof(billPay.ScheduleTimeUtc), "Schedule time must be in the future.");
        }

        if (!ModelState.IsValid)
        {
            var accounts = await _context.Accounts
                .Where(a => a.CustomerID == CustomerID)
                .ToListAsync();

            var payees = await _context.Payees.ToListAsync();

            ViewBag.Accounts = new SelectList(accounts, "AccountNumber", "AccountNumber");
            ViewBag.Payees = new SelectList(payees, "PayeeID", "Name");

            return View(billPay);
        }

        _context.BillPays.Add(billPay);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Bill payment scheduled successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var billPay = await _context.BillPays
            .Include(b => b.Account)
            .FirstOrDefaultAsync(b => b.BillPayID == id && b.Account.CustomerID == CustomerID);

        if (billPay == null)
            return NotFound();

        _context.BillPays.Remove(billPay);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Bill payment cancelled successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Retry(int id)
    {
        var billPay = await _context.BillPays
            .Include(b => b.Account)
            .FirstOrDefaultAsync(b => b.BillPayID == id && b.Account.CustomerID == CustomerID);

        if (billPay == null)
            return NotFound();

        // Clear failure status
        billPay.HasFailed = false;
        billPay.FailureReason = null;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Bill payment will be retried on next processing cycle.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ModifySchedule(int id, DateTime newScheduleTime)
    {
        var billPay = await _context.BillPays
            .Include(b => b.Account)
            .FirstOrDefaultAsync(b => b.BillPayID == id && b.Account.CustomerID == CustomerID);

        if (billPay == null)
            return NotFound();

        if (newScheduleTime <= DateTime.UtcNow)
        {
            TempData["ErrorMessage"] = "Schedule time must be in the future.";
            return RedirectToAction(nameof(Index));
        }

        billPay.ScheduleTimeUtc = newScheduleTime;
        billPay.HasFailed = false;
        billPay.FailureReason = null;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Schedule time updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}