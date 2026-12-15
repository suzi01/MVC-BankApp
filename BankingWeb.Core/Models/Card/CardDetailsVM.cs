namespace BankingWeb.Core.Models.Card;

public class CardDetailsVM
{
    public string Id { get; set; }
    public string CardNumber { get; set; }
    public string AccountNumber { get; set; }
    public string CardBalance { get; set; }
    public string CardStatus { get; set; }
    public string CardLimit { get; set; }
    public bool IsBlocked { get; set; }
    
}