using Assignment_2.AdminPortal.Models;
using Assignment_2.AdminPortal.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment_2.AdminPortal.Controllers;

public class PayeesController : Controller
{
    private readonly IAdminApiService _apiService;

    public PayeesController(IAdminApiService apiService)
    {
        _apiService = apiService;
    }

    public async Task<IActionResult> Index(string postcode)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Admin");

        var payees = await _apiService.GetPayeesAsync(postcode);
        ViewBag.Postcode = postcode;

        return View(payees);
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Admin");

        var payee = await _apiService.GetPayeeAsync(id);

        if (payee == null)
            return NotFound();

        return View(payee);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(PayeeViewModel payee)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("JwtToken")))
            return RedirectToAction("Login", "Admin");

        if (!ModelState.IsValid)
            return View(payee);

        var success = await _apiService.UpdatePayeeAsync(payee);

        if (success)
        {
            TempData["SuccessMessage"] = "Payee updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        ModelState.AddModelError("", "Failed to update payee.");
        return View(payee);
    }
}