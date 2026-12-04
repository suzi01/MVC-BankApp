using MVC_BankApp.Data.Configurations;

namespace MVC_BankApp.Models.Transaction;

public class TransactionsVM
{
    public DateTime Date { get; set; }
    public string Type  { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal BalanceAfter { get; set; }
}