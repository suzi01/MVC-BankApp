namespace BankingWeb.Core.Services;

// Why an operation failed. Services return these for expected business failures instead of throwing,
// so the controller can choose the response (404, ModelState error, TempData message).
// Exceptions are left for real bugs, which should surface as a 500.
public enum ServiceError
{
    None,
    NotFound,           // card doesn't exist or belongs to another customer -> 404 (PRD §6.2)
    CardInactive,
    WrongPin,
    SamePin,
    HasBalance,
    InsufficientFunds,
    RecipientNotFound,
    RecipientInactive,
    SameCard,
    Invalid,
    CardBlocked,
    LimitExceeded,
    EmailTaken,
    EmailMismatch,
    WrongPassword,
}

public record ServiceResult(ServiceError Error = ServiceError.None)
{
    public bool Succeeded => Error == ServiceError.None;

    public static ServiceResult Success() => new();
    public static ServiceResult Fail(ServiceError error) => new(error);
}
