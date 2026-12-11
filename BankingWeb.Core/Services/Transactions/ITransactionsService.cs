using BankingWeb.Core.Models.Transaction;
using BankingWeb.Data;

namespace BankingWeb.Core.Services.Transactions;

public interface ITransactionsService   
{
    Task<IEnumerable<Transaction>> GetAllTransactions();
    Task<IEnumerable<TransactionsVM>> GetTransactions(int id, string customerId);
    Task<bool> Deposit(string customerId, AmountVM amountVM);
    Task<bool> Withdraw(string customerId, AmountVM amountVM);
    Task<bool> Transfer(string customerId, TransferVM transferVM);
}