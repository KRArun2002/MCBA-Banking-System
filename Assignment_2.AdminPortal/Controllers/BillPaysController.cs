using Assignment_2.AdminPortal.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment_2.AdminPortal.Controllers;

public class BillPaysController : Controller
{
    private readonly IAdminApiService _apiService;

    public BillPaysController(IAdminApiService apiService)
    {
        _apiService = apiService;
    }

    public async Task<IActionResult> Index()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Admin");

        var billPays = await _apiService.GetBillPaysAsync();
        return View(billPays);
    }

    [HttpPost]
    public async Task<IActionResult> Block(int id)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Admin");

        var success = await _apiService.BlockBillPayAsync(id);

        if (success)
            TempData["SuccessMessage"] = "Bill payment blocked successfully.";
        else
            TempData["ErrorMessage"] = "Failed to block bill payment.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Unblock(int id)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Admin");

        var success = await _apiService.UnblockBillPayAsync(id);

        if (success)
            TempData["SuccessMessage"] = "Bill payment unblocked successfully.";
        else
            TempData["ErrorMessage"] = "Failed to unblock bill payment.";

        return RedirectToAction(nameof(Index));
    }
}