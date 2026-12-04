using MVC_BankApp.Data;
using MVC_BankApp.Models.Transaction;

namespace MVC_BankApp.Services.Transactions;

public interface ITransactionsService
{
    Task<IEnumerable<Transaction>> GetAllTransactions();
    Task<IEnumerable<TransactionsVM>> GetTransactions(int id, string customerId);
    Task<bool> Deposit(string customerId, AmountVM amountVM);
    Task<bool> Withdraw(string customerId, AmountVM amountVM);
    Task<bool> Transfer(string customerId, TransferVM transferVM);
}