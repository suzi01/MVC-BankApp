using System.Security.Claims;
using BankingWeb.Core.Models.Card;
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
    public async Task<IActionResult> Create()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var newCard = await cardsService.CreateCard(customerId);
        TempData["NewCardMessage"] = newCard.PinNumber;
        return RedirectToAction(nameof(CardConfirmation), new { id = newCard.Id });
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
        try
        {
            var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(customerId))
            {
                return Challenge();
            }

            await cardsService.UpdatePin(customerId, changePin.Id, changePin);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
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
        try
        {
            var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(customerId))
            {
                return Challenge();
            }
            await cardsService.DeleteCard(customerId, id);
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id = id });
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> CardConfirmation(int id)
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }
        var cardDetails = await cardsService.GetCardByCustomerAndCardId(customerId, id);
        if (cardDetails == null)
        {
            return NotFound();
        }
        return View(cardDetails);
    }
}