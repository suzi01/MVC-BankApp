using MVC_BankApp.Data;
using MVC_BankApp.Models.Card;

namespace MVC_BankApp.Services.Cards;

public interface ICardsService
{
    Task<IEnumerable<CardDetailsVM>> GetAllCardsByCustomerId(string customerId);
    Task<CardDetailsVM> GetCardByCustomerId(string customerId);
    Task<bool> CreateCard();
    Task<bool> UpdatePin(Customer customer, Card card, string newPin);
    Task<bool> DeleteCard(string cardNumber);
}