using System.Security.Claims;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingWeb.Web.Controllers;

[Authorize]
public class CustomerController(ICustomerServices customerServices) : Controller
{
    [HttpGet]
    public async Task<IActionResult> CustomerDetails()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }

        var customerDetails = await customerServices.GetCustomer(customerId);
        if (customerDetails == null)
        {
            return View("CustomerNotFound");
        }
        return View(customerDetails);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateDetails(UpdateDetailsVM model)
    {
        if (!ModelState.IsValid)
        {
            return View("CustomerDetails",model);
        }
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }

        var result = await customerServices.UpdateCustomerDetails(customerId, model);
        if (result.Error == ServiceError.NotFound) 
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            switch (result.Error)
            {
                case ServiceError.EmailTaken:
                    ModelState.AddModelError(nameof(model.Email), "That email is already in use.");
                    break;
                case ServiceError.EmailMismatch:
                    ModelState.AddModelError(nameof(model.ConfirmEmail), "Confirm your new email address.");
                    break;
                default:
                    ModelState.AddModelError(string.Empty, "Update failed. Please try again.");
                    break;
            }
            return View("CustomerDetails", model);
        }
        TempData["SuccessMessage"] = "Your details have been updated.";
        return RedirectToAction("CustomerDetails");
    }
}