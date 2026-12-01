using AutoMapper;
using Microsoft.EntityFrameworkCore;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Card;

namespace MVC_BankApp.Services.Cards;

public class CardsService(ApplicationDbContext context, IMapper mapper) : ICardsService
{
    private readonly Random _random = new();
    private const string Nii = "400000";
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

    public async Task<CardDetailsVM> GetCardByCustomerId(string customerId)
    {
        var accountCard = await context.Cards.Where(b => b.User.Id == customerId).ToListAsync();
        // cards need to return last four digits of card
        var mappedCard = mapper.Map<CardDetailsVM>(accountCard.FirstOrDefault());
        return mappedCard;
    }
    
   
    public async Task<bool> CreateCard()
    {
        var cardNumber = CreateCardNumber();
        var accountNumber = CreateAccountNumber();
        var pin = CreatePin();
        var card = new Card
        {
            CardNumber = cardNumber,
            StatusTypeId = (int) CardStatusEnum.Active,
            AccountNumber = accountNumber,
            Balance = 0.0M,
            PinNumber = pin,
            CreatedDateTime = DateTime.UtcNow,  
        };
        context.Cards.Add(card);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> UpdatePin(Customer customer, Card card, string newPin)
    {
        var existingCard = await context.Cards
        .Include(c => c.User)
        .FirstOrDefaultAsync(c => c.CardNumber == card.CardNumber);
        if (existingCard == null || existingCard.User == null || existingCard.User.Id != customer.Id)
        {
            throw new Exception("Card not found or does not belong to the customer");
        }
        // pin saved as hash, comparison needs to be made
        existingCard.PinNumber = newPin;
        context.Cards.Update(existingCard);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteCard(string cardNumber)
    {
        var card = await context.Cards.FindAsync(cardNumber);
        if (card == null)
        {
            throw new Exception("Card not found");
        }
        if (card.StatusTypeId == (int) CardStatusEnum.Inactive)
        {
            throw new Exception("Card is already inactive");
        }
        if(card.Balance > 0)
        {
            throw new Exception("Card cannot be deleted while it has a balance");
        }
        card.StatusTypeId = (int) CardStatusEnum.Inactive;
        context.Cards.Update(card);
        await context.SaveChangesAsync();
        return true;
    }
    
    private string CreateCardNumber()
    {
        var randomAccountNum = _random.Next(100000000, 999999999);
        var accountNum = randomAccountNum.ToString();
        var unfinishedAccount = Nii + accountNum;
        var lastDigit = LuhnCard(unfinishedAccount);
        var cardNum = unfinishedAccount + lastDigit;
        return cardNum;
    }
    
    private string LuhnCard(string cardNum)
    {
        var sum = 0;
        var cardNumLength = cardNum.Length;
        for(var i = 0; i < cardNum.Length; i++)
        {
            var character = cardNum[i];
            var x = (int)Char.GetNumericValue(character);
            var positionFromRight = cardNumLength - i;
            if (positionFromRight % 2 != 0)
            {
                x *=  2;
                if (x>9)
                {
                    x -= 9;
                }
            }
            sum += x;
        }
        var checkSum = (10-(sum % 10)) % 10;
        return checkSum.ToString();
    }

    private string CreatePin()
    {
        var pinNum = _random.Next(1000, 10000);
        return pinNum.ToString();
    }

    private string CreateAccountNumber()
    {
        var weights = new int[] {2,3,4,5,8,7,8};
        var randomAccountNum = _random.Next(1000000, 9999999);
        var accountNumStr = randomAccountNum.ToString();
        var weighedSum = 0;
        for (var i = 0; i < accountNumStr.Length; i++)
        {
            weighedSum += (int)Char.GetNumericValue(accountNumStr[i]) * weights[weights.Length - 1 - i];
        }
        var checkDigit = (11 - (weighedSum % 11)) % 11;

        if (checkDigit == 10)
        {
            checkDigit = 0;
        }
        return accountNumStr + checkDigit;
    }
}