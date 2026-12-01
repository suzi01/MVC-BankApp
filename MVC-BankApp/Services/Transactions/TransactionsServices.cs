using AutoMapper;
using MVC_BankApp.Data;
using Microsoft.EntityFrameworkCore;
    
namespace MVC_BankApp.Services.Transactions;

public class TransactionsServices(ApplicationDbContext context, IMapper mapper)
{
    public async Task<IEnumerable<Transaction>> GetAllTransactions()
    {
        var transactions = await context.Transactions.ToListAsync();
        return transactions;
    }

    public async Task<IEnumerable<Transaction>> GetTransactionsByAccountNumber(string accountNumber)
    {
        var transactions = await context.Transactions
            .Where(t => t.Card.AccountNumber == accountNumber)
            .ToListAsync();
        return transactions;
    }

    public async Task<bool> Deposit(string accountNumber, decimal amount)
    {
        var account = await context.Cards.FirstOrDefaultAsync(c => c.AccountNumber == accountNumber);
        if (account == null)
        {
            return false;
        }

        account.Balance += amount;

        var transaction = new Transaction
        {
            Card = account,
            Description = $"Deposit of {amount}",
            BalanceAfter = account.Balance,
            TransactionTypeId = (int)TransactionType.Deposit,
            TransactionDate = DateTime.UtcNow
        };

        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> Withdraw(string accountNumber, decimal amount)
    {
        var account = await context.Cards.FirstOrDefaultAsync(c => c.AccountNumber == accountNumber);
        if (account == null || account.Balance < amount)
        {
            return false;
        }

        account.Balance -= amount;

        var transaction = new Transaction
        {
            Card = account,
            Description = $"Withdrawal of {amount}",
            BalanceAfter = account.Balance,
            TransactionTypeId = (int)TransactionType.Withdraw,
            TransactionDate = DateTime.UtcNow
        };

        context.Transactions.Add(transaction);
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> Transfer(string fromAccountNumber, string toAccountNumber, decimal amount)
    {
        var fromAccount = await context.Cards.FirstOrDefaultAsync(c => c.AccountNumber == fromAccountNumber);
        var toAccount = await context.Cards.FirstOrDefaultAsync(c => c.AccountNumber == toAccountNumber);

        if (fromAccount == null || toAccount == null || fromAccount.Balance < amount)
        {
            return false;
        }

        fromAccount.Balance -= amount;
        toAccount.Balance += amount;

        var transaction = new Transaction
        {
            Card = fromAccount,
            Description = $"Transfer to {toAccountNumber}",
            BalanceAfter = fromAccount.Balance,
            TransactionTypeId = (int)TransactionType.TransferOut,
            TransactionDate = DateTime.UtcNow
        };

        context.Transactions.Add(transaction);

        var toTransaction = new Transaction
        {
            Card = toAccount,
            Description = $"Transfer from {fromAccountNumber}",
            BalanceAfter = toAccount.Balance,
            TransactionTypeId = (int)TransactionType.TransferIn,
            TransactionDate = DateTime.UtcNow
        };

        context.Transactions.Add(toTransaction);
        await context.SaveChangesAsync();
        return true;
    }
}
