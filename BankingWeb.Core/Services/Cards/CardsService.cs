using AutoMapper;
using BankingWeb.Core.Models.Card;
using BankingWeb.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BankingWeb.Core.Security;


namespace BankingWeb.Core.Services.Cards;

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
        var user = await context.Users.FindAsync(customerId) ?? throw new InvalidOperationException("User not found");

        var cardNumber = await GenerateUniqueAsync(CardNumberGenerator.GenerateCardNumber,
            n => context.Cards.AnyAsync(c => c.CardNumber == n));

        var accountNumber = await GenerateUniqueAsync(AccountNumberGenerator.GenerateAccountNumber,
            n => context.Cards.AnyAsync(c => c.AccountNumber == n));
            
        var pin = PinGenerator.GeneratePin();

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

    public async Task<ServiceResult> UpdatePin(string customerId, int id, ChangePinVM changePin)
    {
        var existingCard = await context.Cards
        .Include(c => c.User)
        .FirstOrDefaultAsync(c => c.Id == id && c.User.Id == customerId);
        if (existingCard == null )
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if(existingCard.StatusTypeId != (int) CardStatusEnum.Active)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }

        if (pinHasher.VerifyHashedPassword(existingCard.User, existingCard.PinNumber, changePin.OldPin) == PasswordVerificationResult.Failed)
        {
            return ServiceResult.Fail(ServiceError.WrongPin);
        }
        if (pinHasher.VerifyHashedPassword(existingCard.User, existingCard.PinNumber, changePin.NewPin) !=PasswordVerificationResult.Failed)
        {
            return ServiceResult.Fail(ServiceError.SamePin);
        }
        existingCard.PinNumber = pinHasher.HashPassword(existingCard.User, changePin.NewPin);
        await context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteCard(string customerId, int cardId)
    {
        var card = await context.Cards
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.Id == cardId);
        if (card == null || card.User == null || card.User.Id != customerId)
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if (card.StatusTypeId == (int) CardStatusEnum.Inactive)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }
        if(card.Balance > 0)
        {
            return ServiceResult.Fail(ServiceError.HasBalance);
        }
        card.StatusTypeId = (int) CardStatusEnum.Inactive;
        await context.SaveChangesAsync();
        return ServiceResult.Success();
    }
    

    public async Task<ServiceResult> BlockCard(string customerId, int cardId)
    {
        var card = await context.Cards.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card == null || card.User.Id != customerId) 
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if(card.IsBlocked) 
        {
            return ServiceResult.Fail(ServiceError.CardBlocked);
        }
        if(card.StatusTypeId == (int) CardStatusEnum.Inactive)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }
        card.IsBlocked = true;
        await context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UnblockCard(string customerId, int cardId)
    {
        var card = await context.Cards.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card == null || card.User.Id != customerId) 
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if(card.StatusTypeId == (int) CardStatusEnum.Inactive)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }
        card.IsBlocked = false;
        await context.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateCardLimit(string customerId, int cardId, CardLimitVM newLimit)
    {
        var card = await context.Cards.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == cardId);
        if (card == null || card.User.Id != customerId)
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if(card.StatusTypeId == (int) CardStatusEnum.Inactive)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }
        if(newLimit.NewLimit < 1)
        {
            return ServiceResult.Fail(ServiceError.Invalid);
        }
        if(newLimit.NewLimit > 10000)
        {
            return ServiceResult.Fail(ServiceError.Invalid);
        }
        card.Limit = newLimit.NewLimit;
        await context.SaveChangesAsync();
        return ServiceResult.Success();
    }
}