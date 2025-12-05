using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Assignment_2.Data;
using Assignment_2.Models;
using SimpleHashing.Net;

namespace Assignment_2.Controllers
{
    [Route("/Mcba/SecureLogin")]
    public class LoginController : Controller
    {
        private static readonly ISimpleHash s_simpleHash = new SimpleHash();
        private readonly McbaContext _context;

        public LoginController(McbaContext context)
        {
            _context = context;
        }

        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string loginID, string password)
        {
            var login = await _context.Logins
                .Include(x => x.Customer)
                .FirstOrDefaultAsync(x => x.LoginID == loginID);

            if (login == null || string.IsNullOrEmpty(password) || 
                !s_simpleHash.Verify(password, login.PasswordHash))
            {
                ModelState.AddModelError("LoginFailed", "Login failed, please try again.");
                return View(new Login { LoginID = loginID });
            }

            // Login customer
            HttpContext.Session.SetInt32(nameof(Customer.CustomerID), login.CustomerID);
            HttpContext.Session.SetString(nameof(Customer.Name), login.Customer.Name);

            return RedirectToAction("Index", "Customer");
        }

        [Route("LogoutNow")]
        public IActionResult Logout()
        {
            // Logout customer
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}