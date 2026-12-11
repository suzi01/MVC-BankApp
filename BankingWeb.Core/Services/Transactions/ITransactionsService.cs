using BankingWeb.Core.Models.Transaction;
using BankingWeb.Data;

namespace BankingWeb.Core.Services.Transactions;

public interface ITransactionsService   
{
    Task<IEnumerable<Transaction>> GetAllTransactions();
    Task<IEnumerable<TransactionsVM>> GetTransactions(int id, string customerId);
    Task<ServiceResult> Deposit(string customerId, AmountVM amountVM);
    Task<ServiceResult> Withdraw(string customerId, AmountVM amountVM);
    Task<ServiceResult> Transfer(string customerId, TransferVM transferVM);
}