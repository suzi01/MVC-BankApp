using BankingWeb.Core.Models.Card;

namespace BankingWeb.Core.Services.Cards;

public interface ICardsService
{
    Task<IEnumerable<CardDetailsVM>> GetAllCardsByCustomerId(string customerId);
    Task<CardDetailsVM?> GetCardByCustomerAndCardId(string customerId, int cardId);
    Task<CreateCardVM> CreateCard(string customerId);
    Task<bool> UpdatePin(string customerId, int id, ChangePinVM changePin);
    Task<bool> DeleteCard(string customerId, int cardId);
}