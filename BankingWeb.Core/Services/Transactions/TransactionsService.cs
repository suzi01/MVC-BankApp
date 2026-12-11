using AutoMapper;
using Microsoft.EntityFrameworkCore;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Data;


namespace BankingWeb.Core.Services.Transactions;

public class TransactionsService(ApplicationDbContext context, IMapper mapper) : ITransactionsService
{
    public async Task<IEnumerable<Transaction>> GetAllTransactions()
    {
        var transactions = await context.Transactions.ToListAsync();
        return transactions;
    }

    public async Task<IEnumerable<TransactionsVM>> GetTransactions( int id, string customerId)
    {
        var transactions = await context.Transactions
            .Where(t => t.Card.Id == id && t.Card.User.Id == customerId)
            .OrderByDescending(t => t.TransactionDate)
            .ToListAsync();
        var mappedTransactions = mapper.Map<IEnumerable<TransactionsVM>>(transactions);
        return mappedTransactions;
    }

    public async Task<bool> Deposit( string customerId, AmountVM amountVM)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        var credited = await context.Cards
        .Where(c => c.Id == amountVM.Id && c.User.Id == customerId && c.StatusTypeId == (int)CardStatusEnum.Active)
        .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance + amountVM.Amount));
        if (credited == 0)
        {
            return false;
        }

        var account = await context.Cards.FirstAsync(c => c.Id == amountVM.Id);

        context.Transactions.Add(new Transaction
        {
            Card = account,
            Description = $"Deposit of {amountVM.Amount}",
            Amount = amountVM.Amount,
            BalanceAfter = account.Balance,
            TransactionTypeId = (int)TransactionTypeEnum.Deposit,
            TransactionDate = DateTime.UtcNow,
            CardId = account.Id
        });
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> Withdraw(string customerId, AmountVM amountVM)
    {

        await using var transaction = await context.Database.BeginTransactionAsync();

        var debited = await context.Cards
            .Where(c => c.Id == amountVM.Id && c.User.Id == customerId && c.StatusTypeId == (int)CardStatusEnum.Active && c.Balance >= amountVM.Amount)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance - amountVM.Amount));
        if (debited == 0)
        {
            return false;
        }
        var updatedAccount = await context.Cards.FirstAsync(c => c.Id == amountVM.Id);

        context.Transactions.Add(new Transaction
        {
            Card = updatedAccount,
            Description = $"Withdrawal of {amountVM.Amount}",
            Amount = amountVM.Amount,
            BalanceAfter = updatedAccount.Balance,
            TransactionTypeId = (int)TransactionTypeEnum.Withdraw,
            TransactionDate = DateTime.UtcNow,
            CardId = updatedAccount.Id
        });
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> Transfer(string customerId, TransferVM transferVM)
    {

        var fromAccount = await context.Cards.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == transferVM.Id && c.User.Id == customerId);

        var toAccount = await context.Cards.AsNoTracking()
            .FirstOrDefaultAsync(c => c.AccountNumber == transferVM.RecipientAccount);

        if(fromAccount == null || toAccount == null)
        {
            throw new InvalidOperationException("Invalid transfer: one or both accounts not found.");
        }
        if(fromAccount.Id == toAccount.Id)
        {
            throw new InvalidOperationException("Invalid transfer: cannot transfer to the same account.");
        }

        if(fromAccount.StatusTypeId != (int)CardStatusEnum.Active || toAccount.StatusTypeId != (int)CardStatusEnum.Active)
        {
            throw new InvalidOperationException("Invalid transfer: one or both accounts are not active.");
        }

        await using var transaction = await context.Database.BeginTransactionAsync();

        var debited = await context.Cards
            .Where(c => c.Id == fromAccount.Id && c.Balance >= transferVM.Amount && c.StatusTypeId == (int)CardStatusEnum.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance - transferVM.Amount));

        if(debited == 0)
        {
            throw new InvalidOperationException("Invalid transfer: insufficient funds.");
        }

        var credited = await context.Cards
            .Where(c => c.Id == toAccount.Id && c.StatusTypeId == (int)CardStatusEnum.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance + transferVM.Amount));
        if(credited == 0)
        {
            throw new InvalidOperationException("Invalid transfer: one or both accounts are not active.");
        }
        
        var fromCard = await context.Cards.FirstAsync(c => c.Id == fromAccount.Id);
        var toCard = await context.Cards.FirstAsync(c => c.Id == toAccount.Id);


        context.Transactions.Add(new Transaction
        {
            Card = fromCard,
            Description = $"Transfer to {transferVM.RecipientAccount}",
            Amount = transferVM.Amount,
            BalanceAfter = fromCard.Balance,
            TransactionTypeId = (int)TransactionTypeEnum.TransferOut,
            TransactionDate = DateTime.UtcNow,
            CardId = fromAccount.Id
        });


        context.Transactions.Add(new Transaction
        {
            Card = toCard,
            Amount = transferVM.Amount,
            Description = $"Transfer from {fromAccount.AccountNumber}",
            BalanceAfter = toCard.Balance,
            TransactionTypeId = (int)TransactionTypeEnum.TransferIn,
            TransactionDate = DateTime.UtcNow,
            CardId = toAccount.Id
        });
        await context.SaveChangesAsync();   
        await transaction.CommitAsync();
        return true;
    }
}
