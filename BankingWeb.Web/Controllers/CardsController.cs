using System.Security.Claims;
using BankingWeb.Core.Models.Card;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Cards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BankingWeb.Web.Controllers;

[Authorize]
public class CardsController(ICardsService cardsService) :Controller
{
    
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var cards = await cardsService.GetAllCardsByCustomerId(customerId);
        return View(cards);
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    // PRD §6.4: the plaintext PIN exists only in this one response. No redirect, no TempData, no query string,
    // and the browser is told not to store the page.
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Create()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var newCard = await cardsService.CreateCard(customerId);
        return View("CardConfirmation", newCard);
    }
    
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var card = await cardsService.GetCardByCustomerAndCardId(customerId, id);
        if (card == null)
        {
            return NotFound();
        }
        return View(card);
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePin(ChangePinVM changePin)
    {
        if (!ModelState.IsValid)
        {
            return View(changePin);
        }
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }

        var result = await cardsService.UpdatePin(customerId, changePin.Id, changePin);
        if (result.Error == ServiceError.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error.ToMessage());
            return View(changePin);
        }
        TempData["SuccessMessage"] = "PIN changed successfully.";
        return RedirectToAction(nameof(Details), new { id = changePin.Id });
    }
    
    [HttpGet]
    public async Task<IActionResult> ChangePin(int id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var card = await cardsService.GetCardByCustomerAndCardId(customerId, id);
        if (card == null)
        {
            return NotFound();
        }
        return View(new ChangePinVM { Id = id });
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }

        var result = await cardsService.DeleteCard(customerId, id);
        if (result.Error == ServiceError.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Error.ToMessage();
            return RedirectToAction(nameof(Details), new { id = id });
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Block(int id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var results = await cardsService.BlockCard(customerId, id);
        if (results.Error == ServiceError.NotFound)
        {
            return NotFound();
        }
        if (!results.Succeeded) {
            TempData["ErrorMessage"] = results.Error.ToMessage();
            return RedirectToAction(nameof(Details), new { id });
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unblock( int id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId)) 
        {
            return Challenge();
        }

        var result = await cardsService.UnblockCard(customerId, id);
        if (result.Error == ServiceError.NotFound)
        {
            return NotFound();
        }
        if (!result.Succeeded) 
        {
            TempData["ErrorMessage"] = result.Error.ToMessage();
        }
        return RedirectToAction(nameof(Details), new { id });
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCardLimit(int id, CardLimitVM model)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        if (!ModelState.IsValid) {
            return View(model);
        }
        var result = await cardsService.UpdateCardLimit(customerId, id, model);
        if (!result.Succeeded) {
            TempData["ErrorMessage"] = result.Error.ToMessage(); 
            return View(model);
        }
        TempData["SuccessMessage"] = "Limit updated";
        return RedirectToAction(nameof(Details), new { id });
    }
}