using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Assignment_2.Models;

namespace Assignment_2.Filters
{
    public class AuthorizationAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var customerID = context.HttpContext.Session.GetInt32(nameof(Customer.CustomerID));
            
            if (!customerID.HasValue)
            {
                // Unauthorized user, redirect to login page
                context.Result = new RedirectToActionResult("Login", "Login", null);
            }
        }
    }
}