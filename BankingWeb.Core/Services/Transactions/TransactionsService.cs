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
            .OrderByDescending(t => t.TransactionDate).Reverse()
            .ToListAsync();
        var mappedTransactions = mapper.Map<IEnumerable<TransactionsVM>>(transactions);
        return mappedTransactions;
    }

    // Finds the customer's card and checks it can be used. Returns null if it can.
    private async Task<ServiceResult?> CheckOwnActiveCard(string customerId, int cardId)
    {
        var card = await context.Cards.AsNoTracking()
            .Where(c => c.Id == cardId && c.User.Id == customerId)
            .Select(c => new { c.StatusTypeId })
            .FirstOrDefaultAsync();
        if (card == null)
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if (card.StatusTypeId != (int)CardStatusEnum.Active)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }
        return null;
    }

    public async Task<ServiceResult> Deposit( string customerId, AmountVM amountVM)
    {
        var problem = await CheckOwnActiveCard(customerId, amountVM.Id);
        if (problem != null)
        {
            return problem;
        }

        await using var transaction = await context.Database.BeginTransactionAsync();

        // Still conditional: the card could have been closed since the check above.
        var credited = await context.Cards
        .Where(c => c.Id == amountVM.Id && c.User.Id == customerId && c.StatusTypeId == (int)CardStatusEnum.Active)
        .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance + amountVM.Amount));
        if (credited == 0)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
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
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> Withdraw(string customerId, AmountVM amountVM)
    {
        var problem = await CheckOwnActiveCard(customerId, amountVM.Id);
        if (problem != null)
        {
            return problem;
        }

        await using var transaction = await context.Database.BeginTransactionAsync();

        // Card ownership and status are already checked, so zero rows here means the balance was too low.
        var debited = await context.Cards
            .Where(c => c.Id == amountVM.Id && c.User.Id == customerId && c.StatusTypeId == (int)CardStatusEnum.Active && c.Balance >= amountVM.Amount)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance - amountVM.Amount));
        if (debited == 0)
        {
            return ServiceResult.Fail(ServiceError.InsufficientFunds);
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
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> Transfer(string customerId, TransferVM transferVM)
    {

        var fromAccount = await context.Cards.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == transferVM.Id && c.User.Id == customerId);
        if(fromAccount == null)
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        if(fromAccount.StatusTypeId != (int)CardStatusEnum.Active)
        {
            return ServiceResult.Fail(ServiceError.CardInactive);
        }

        var toAccount = await context.Cards.AsNoTracking()
            .FirstOrDefaultAsync(c => c.AccountNumber == transferVM.RecipientAccount);
        if(toAccount == null)
        {
            return ServiceResult.Fail(ServiceError.RecipientNotFound);
        }
        if(fromAccount.Id == toAccount.Id)
        {
            return ServiceResult.Fail(ServiceError.SameCard);
        }
        if(toAccount.StatusTypeId != (int)CardStatusEnum.Active)
        {
            return ServiceResult.Fail(ServiceError.RecipientInactive);
        }

        // Returning before CommitAsync disposes the transaction, which rolls back any debit already made.
        await using var transaction = await context.Database.BeginTransactionAsync();

        var debited = await context.Cards
            .Where(c => c.Id == fromAccount.Id && c.Balance >= transferVM.Amount && c.StatusTypeId == (int)CardStatusEnum.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance - transferVM.Amount));

        if(debited == 0)
        {
            return ServiceResult.Fail(ServiceError.InsufficientFunds);
        }

        var credited = await context.Cards
            .Where(c => c.Id == toAccount.Id && c.StatusTypeId == (int)CardStatusEnum.Active)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Balance, c => c.Balance + transferVM.Amount));
        if(credited == 0)
        {
            return ServiceResult.Fail(ServiceError.RecipientInactive);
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
        return ServiceResult.Success();
    }
}
