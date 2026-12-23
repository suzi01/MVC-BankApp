using BankingWeb.Core.Models;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Data;

namespace BankingWeb.Core.Services.Transactions;

public interface ITransactionsService   
{
    Task<IEnumerable<Transaction>> GetAllTransactions();
    Task<PaginatedList<TransactionsVM>?> GetTransactions( int id, int page, string customerId, TransactionTypeEnum? type, DateTime? from, DateTime? to, string search = "", int pageSize = 10);
    Task<ServiceResult> Deposit(string customerId, AmountVM amountVM);
    Task<ServiceResult> Withdraw(string customerId, AmountVM amountVM);
    Task<ServiceResult> Transfer(string customerId, TransferVM transferVM);
    Task<decimal> GetLimit(string customerId);
}