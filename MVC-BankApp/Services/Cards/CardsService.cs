using AutoMapper;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Card;

namespace MVC_BankApp.Services.Cards;

public class CardsService(ApplicationDbContext context, IMapper mapper, IPasswordHasher<Customer> pinHasher) : ICardsService
{

    private const int MaxNumberAttempts = 10;

    private static async Task<string> GenerateUniqueAsync(Func<string> generate, Func<string, Task<bool>> isTaken)
    {
        for (var attempt = 0; attempt < MaxNumberAttempts; attempt++)
        {
            var candidate = generate();
            if (!await isTaken(candidate))
            {
                return candidate;
            }
        }
        throw new InvalidOperationException("Could not generate a unique number");
    }

    // public async Task<IEnumerable<CardDetailsVM>> GetAllCards()
    // {
    //     var cards = context.Cards.ToListAsync();
    //     var mappedCards = mapper.Map<IEnumerable<CardDetailsVM>>(cards);
    //     
    //     return mappedCards;
    // }

    // public async Task<Card> GetCardByAccountNumber(string accountNumber)
    // {
    //     return null;
    // }


    public async Task<IEnumerable<CardDetailsVM>> GetAllCardsByCustomerId(string customerId)
    {
        var accountCards = await context.Cards.Where(b => b.User.Id == customerId).ToListAsync();
        var mappedCards = mapper.Map<IEnumerable<CardDetailsVM>>(accountCards);
        return mappedCards;
    }

    public async Task<CardDetailsVM?> GetCardByCustomerAndCardId(string customerId, int cardId)
    {
        var accountCard = await context.Cards.FirstOrDefaultAsync(b => b.User.Id == customerId && b.Id == cardId);
        if (accountCard == null)
        {
            return null;
        }
        var mappedCard = mapper.Map<CardDetailsVM>(accountCard);
        return mappedCard;
    }
    
   
    public async Task<CreateCardVM> CreateCard(string customerId)
    {
        var user = await context.Users.FindAsync(customerId);
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }
        var cardNumber = await GenerateUniqueAsync(Core.Security.CardNumberGenerator.GenerateCardNumber,
            n => context.Cards.AnyAsync(c => c.CardNumber == n));
        var accountNumber = await GenerateUniqueAsync(Core.Security.AccountNumberGenerator.GenerateAccountNumber,
            n => context.Cards.AnyAsync(c => c.AccountNumber == n));
        var pin = Core.Security.PinGenerator.GeneratePin();

        var account = await context.Accounts.FirstOrDefaultAsync(a => a.UserId == customerId)
            ?? new Account
            {
                UserId = customerId,
                StatusTypeId = (int) CardStatusEnum.Active,
                CreatedAt = DateTime.UtcNow,
                Cards = new List<Card>()
            };

        var card = new Card
        {
            CardNumber = cardNumber,
            StatusTypeId = (int) CardStatusEnum.Active,
            AccountNumber = accountNumber,
            Balance = 0.0M,
            PinNumber = pinHasher.HashPassword(user, pin),
            CreatedDateTime = DateTime.UtcNow,
            User = user,
            Account = account
        };
        context.Cards.Add(card);
        await context.SaveChangesAsync();
        var mappedCard = mapper.Map<CreateCardVM>(card);
        mappedCard.PinNumber = pin; // Include the plain PIN in the returned view model if needed
        return mappedCard;
    }

    public async Task<bool> UpdatePin(string customerId, int id, ChangePinVM changePin)
    {
        var existingCard = await context.Cards
        .Include(c => c.User)
        .FirstOrDefaultAsync(c => c.Id == id && c.User.Id == customerId);
        if (existingCard == null )
        {
            throw new InvalidOperationException("Card not found or does not belong to the customer");
        }
        if(existingCard.StatusTypeId != (int) CardStatusEnum.Active)
        {
            throw new InvalidOperationException("Card is not active");
        }

        if (pinHasher.VerifyHashedPassword(existingCard.User, existingCard.PinNumber, changePin.OldPin) == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("Current PIN is incorrect");
        }
        if (pinHasher.VerifyHashedPassword(existingCard.User, existingCard.PinNumber, changePin.NewPin) !=PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("New PIN cannot be the same as the old PIN");
        }
        existingCard.PinNumber = pinHasher.HashPassword(existingCard.User, changePin.NewPin);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteCard(string customerId, int cardId)
    {
        var card = await context.Cards
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == cardId);
        if (card == null || card.User == null || card.User.Id != customerId)
        {
            throw new InvalidOperationException("Card not found or does not belong to the customer");
        }
        if (card.StatusTypeId == (int) CardStatusEnum.Inactive)
        {
            throw new InvalidOperationException("Card is already inactive");
        }
        if(card.Balance > 0)
        {
            throw new InvalidOperationException("Card cannot be deleted while it has a balance");
        }
        card.StatusTypeId = (int) CardStatusEnum.Inactive;
        await context.SaveChangesAsync();
        return true;
    }
    
}