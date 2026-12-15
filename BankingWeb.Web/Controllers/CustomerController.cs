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
    public async Task<IActionResult> CustomerDetails(string id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        if(id != customerId){ 
            return Forbid(); 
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
            return View(model);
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
        return RedirectToAction("CustomerDetails");
    }
}