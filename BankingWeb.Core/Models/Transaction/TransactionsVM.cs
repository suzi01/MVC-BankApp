
namespace BankingWeb.Core.Models.Transaction;

public class TransactionsVM
{
    public DateTime Date { get; set; }
    public string Type  { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal BalanceAfter { get; set; }
}