namespace BankingWeb.Core.Models.Card;

public class CreateCardVM
{
    public int Id { get; set; }
    public string CardNumber { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string PinNumber { get; set; } = string.Empty;
}