using BankingWeb.Core.Models.Card;

namespace BankingWeb.Core.Services.Cards;

public interface ICardsService
{
    Task<IEnumerable<CardDetailsVM>> GetAllCardsByCustomerId(string customerId);
    Task<CardDetailsVM?> GetCardByCustomerAndCardId(string customerId, int cardId);
    Task<CreateCardVM> CreateCard(string customerId);
    Task<ServiceResult> UpdatePin(string customerId, int id, ChangePinVM changePin);
    Task<ServiceResult> DeleteCard(string customerId, int cardId);
    Task<ServiceResult> UpdateCardLimit(string customerId, int cardId, CardLimitVM newLimit);
    Task<ServiceResult> BlockCard(string customerId, int cardId);
    Task<ServiceResult> UnblockCard(string customerId, int cardId);
}