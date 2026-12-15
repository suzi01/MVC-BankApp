using BankingWeb.Core.Models;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Data;

namespace BankingWeb.Core.Services.Transactions;

public interface ITransactionsService   
{
    Task<IEnumerable<Transaction>> GetAllTransactions();
    Task<PaginatedList<TransactionsVM>> GetTransactions( int id, string customerId, TransactionTypeEnum? type, DateTime? from, DateTime? to, bool ascending = true, int page = 1, int pageSize = 10);
    Task<ServiceResult> Deposit(string customerId, AmountVM amountVM);
    Task<ServiceResult> Withdraw(string customerId, AmountVM amountVM);
    Task<ServiceResult> Transfer(string customerId, TransferVM transferVM);
    Task<decimal> GetLimit(string customerId);
}