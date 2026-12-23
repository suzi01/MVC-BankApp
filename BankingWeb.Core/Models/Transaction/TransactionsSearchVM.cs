using BankingWeb.Core.Services.Transactions;

namespace BankingWeb.Core.Models.Transaction;

public class TransactionsSearchVM
{
    public string? Search { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public TransactionTypeEnum? Type { get; set; }

    public PaginatedList<TransactionsVM>? Transactions { get; set; }
}