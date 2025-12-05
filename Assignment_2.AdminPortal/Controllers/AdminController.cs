using Assignment_2.AdminPortal.Services;
using Microsoft.AspNetCore.Mvc;

namespace Assignment_2.AdminPortal.Controllers;

public class AdminController : Controller
{
    private readonly IAdminApiService _apiService;

    public AdminController(IAdminApiService apiService)
    {
        _apiService = apiService;
    }

    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Login(string username, string password)
    {
        var token = await _apiService.LoginAsync(username, password);

        if (token != null)
        {
            HttpContext.Session.SetString("JwtToken", token);
            HttpContext.Session.SetString("AdminUsername", username);
            return RedirectToAction("Index", "Payees");
        }

        ModelState.AddModelError("", "Invalid credentials");
        return View();
    }

    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return RedirectToAction(nameof(Login));
    }
}