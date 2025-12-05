using Microsoft.AspNetCore.Mvc;
using Assignment_2.Models;

namespace Assignment_2.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            // Check if user is already logged in
            if (HttpContext.Session.GetInt32(nameof(Customer.CustomerID)).HasValue)
            {
                return RedirectToAction("Index", "Customer");
            }

            return View();
        }
    }
}