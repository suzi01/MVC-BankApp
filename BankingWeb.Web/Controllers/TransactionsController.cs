using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using BankingWeb.Core.Models;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Transactions;

namespace BankingWeb.Web.Controllers;

[Authorize]
public class TransactionsController(ITransactionsService transactionsService):Controller
{
    
    private async Task<decimal> GetLimit(string customerId)
    {
        return await transactionsService.GetLimit(customerId);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deposit(AmountVM amountVM)
    {
        if(!ModelState.IsValid )
        {
            return View(amountVM);
        }
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if(string.IsNullOrEmpty(customerId))
            return Challenge();
        
        var result = await transactionsService.Deposit(customerId, amountVM);
        if(result.Error == ServiceError.NotFound)
            return NotFound();
        if(!result.Succeeded)
        {
            var limit = await GetLimit(customerId);
            ModelState.AddModelError(string.Empty, result.Error.ToMessage(limit));
            return View(amountVM);
        }
        // navigate to a different view if needed, e.g., redirect to a success page
        TempData["SuccessMessage"] = "Deposit successful.";
        return RedirectToAction("Details", "Cards", new { id = amountVM.Id });
    }

    [HttpGet]
    public IActionResult Deposit(int id)
    {
        var amountVM = new AmountVM { Id = id };
        return View(amountVM);
    }
    
    [HttpGet]
    public IActionResult Withdraw(int id)
    {
        var amountVM = new AmountVM { Id = id };
        return View(amountVM);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw( AmountVM amountVM)
    {
        if(!ModelState.IsValid)
        {
            return View(amountVM);
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if(string.IsNullOrEmpty(customerId))
            return Challenge();

        var result = await transactionsService.Withdraw(customerId, amountVM);
        if(result.Error == ServiceError.NotFound)
            return NotFound();
        if(!result.Succeeded)
        {
            var limit = await GetLimit(customerId);
            ModelState.AddModelError(string.Empty, result.Error.ToMessage(limit));
            return View(amountVM);
        }
        TempData["SuccessMessage"] = "Withdraw successful.";
        return RedirectToAction("Details", "Cards", new { id = amountVM.Id });
    }
    
    [HttpGet]
    public IActionResult Transfer(int id)
    {
        var transferVM = new TransferVM { Id = id };
        return View(transferVM);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(TransferVM transferVM)
    {
        if(!ModelState.IsValid)
        {
            return View(transferVM);
        }

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if(string.IsNullOrEmpty(customerId))
            return Challenge();

        var result = await transactionsService.Transfer(customerId, transferVM);
        if(result.Error == ServiceError.NotFound)
            return NotFound();
        if(!result.Succeeded)
        {
            var limit = await GetLimit(customerId);
            ModelState.AddModelError(string.Empty, result.Error.ToMessage(limit));
            return View(transferVM);
        }
        TempData["SuccessMessage"] = "Transfer successful.";
        return RedirectToAction("Details", "Cards", new { id = transferVM.Id });
    }
    
    [HttpGet]
    public async Task<IActionResult> History(int id, int page = 1, TransactionTypeEnum? type = null, DateTime? from = null, DateTime? to = null, string search = "")
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if(string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }

        search = string.IsNullOrWhiteSpace(search) ? "" : search.Trim()[..Math.Min(search.Trim().Length, 100)];

        var model = new TransactionsSearchVM { Search = search, From = from, To = to, Type = type };

        if(from > to)
        {
            ModelState.AddModelError(string.Empty, "From date must be before to date.");
            return View(model);
        }
        var transactions = await transactionsService.GetTransactions( id, page, customerId, type, from, to, search);
        if(transactions == null)
        {
            return NotFound();
        }

        model.Transactions = transactions;
        return View(model);
    }
}
