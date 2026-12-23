using AutoMapper;
using Microsoft.EntityFrameworkCore;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Data;
using BankingWeb.Core.Models;


namespace BankingWeb.Core.Services.Transactions;

public class TransactionsService(ApplicationDbContext context, IMapper mapper) : ITransactionsService
{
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

    public async Task<IEnumerable<Transaction>> GetAllTransactions()
    {
        var transactions = await context.Transactions.ToListAsync();
        return transactions;
    }

    public async Task<decimal> GetLimit(string customerI)
    {
        var limit = await context.Cards.Where(c => c.User.Id == customerI).Select(c => c.Limit).FirstOrDefaultAsync();
        return limit;
    }

    public async Task<PaginatedList<TransactionsVM>?> GetTransactions( int id, int page, string customerId, TransactionTypeEnum? type, DateTime? from, DateTime? to, string search = "", int pageSize = 10)
    {
        var problem = await CheckOwnActiveCard(customerId, id);
        if(problem?.Error == ServiceError.NotFound)
        {
            return null;
        }

        // Filters first, so the count and page total reflect what the customer is actually viewing.
        var query = context.Transactions
            .Where(t => t.Card.Id == id && t.Card.User.Id == customerId)
            .Where(t => type == null || t.TransactionTypeId == (int)type)
            .Where(t => from == null || t.TransactionDate >= from.Value.Date)
            .Where(t => to == null || t.TransactionDate < to.Value.Date.AddDays(1))
            .Where(t => string.IsNullOrWhiteSpace(search) || t.Description != null && EF.Functions.Like(t.Description, $"%{search}%"));

        var total = await query.CountAsync();
        var totalPages = (int)Math.Ceiling((double)total / pageSize);
        page = Math.Clamp(page, 1, Math.Max(totalPages, 1));

        var transactions = await query
            .OrderByDescending(t => t.TransactionDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var mappedTransactions = mapper.Map<IEnumerable<TransactionsVM>>(transactions);
        return new PaginatedList<TransactionsVM>(mappedTransactions, page, totalPages);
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

        var blockedOrLimited = await context.Cards.Where(c => c.Id == amountVM.Id).Select(c => new { c.IsBlocked, c.Limit }).FirstAsync();
        if (blockedOrLimited.IsBlocked) {
            return ServiceResult.Fail(ServiceError.CardBlocked);
        }
        if(amountVM.Amount > blockedOrLimited.Limit)
        {
            return ServiceResult.Fail(ServiceError.LimitExceeded);
        }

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
        if(fromAccount.IsBlocked)
        {
            return ServiceResult.Fail(ServiceError.CardBlocked);
        }
        if(transferVM.Amount > fromAccount.Limit)
        {
            return ServiceResult.Fail(ServiceError.LimitExceeded);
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
