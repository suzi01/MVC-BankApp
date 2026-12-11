using BankingWeb.Core.Services;

namespace BankingWeb.Web.Controllers;

// User-facing wording lives in the web layer; services only say what went wrong.
public static class ServiceErrorMessages
{
    public static string ToMessage(this ServiceError error) => error switch
    {
        ServiceError.CardInactive => "This card is closed and can't be used.",
        ServiceError.WrongPin => "Current PIN is incorrect.",
        ServiceError.SamePin => "New PIN cannot be the same as the current PIN.",
        ServiceError.HasBalance => "A card can only be closed when its balance is zero.",
        ServiceError.InsufficientFunds => "Insufficient funds.",
        ServiceError.RecipientNotFound => "No card was found with that account number.",
        ServiceError.RecipientInactive => "The recipient's card is closed and can't receive transfers.",
        ServiceError.SameCard => "You can't transfer to the same card.",
        _ => "Something went wrong. Please try again."
    };
}
