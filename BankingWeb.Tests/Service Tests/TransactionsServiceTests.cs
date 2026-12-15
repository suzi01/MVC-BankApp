using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Transaction;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Transactions;
using BankingWeb.Data;

namespace BankingWeb.Tests.Service_Tests;

public class TransactionsServiceTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static Transaction NewTransaction(int id = 1, int cardId=1, int typeId=1, string userId="1") => new() { 
        Id = id,
        Amount = 100,
        TransactionDate = DateTime.Now,
        Description = "Test",
        TransactionTypeId = typeId,
        Card = new Card{Id = cardId, User = new Customer{Id = userId}}
    };


    private static (TransactionsService service, Mock<ApplicationDbContext> db) Arrange(
        IEnumerable<Transaction>? transaction = null,
        bool isBlocked = false)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var db = new Mock<ApplicationDbContext>(options);
        db.Setup(c => c.Transactions).Returns((transaction ?? Enumerable.Empty<Transaction>()).ToList().BuildMockDbSet().Object);
        db.Setup(c => c.Cards).Returns(new List<Card>() { new Card{IsBlocked = isBlocked} }.BuildMockDbSet().Object);

        var service = new TransactionsService(db.Object, Mapper);
        return (service, db);
    }

    private static AmountVM NewAmountVM(int id=1, decimal amount = 100) => new() { Id = id, Amount = amount };

    private static TransferVM NewTransferVM(int id = 1, string recipientAccount = "222222222", decimal amount = 100) =>
        new() { Id = id, RecipientAccount = recipientAccount, Amount = amount };

    [Fact]
    public async Task GetTransactions_ReturnsAllCustomerTransactions()
    {
        var (service, db) = Arrange(new List<Transaction> {
            NewTransaction(1,2,1,"2"),
            NewTransaction(2,2,1,"2"),
            NewTransaction(3,3)
        });

        var result = await service.GetTransactions(2,"2", null, null,null);
        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count());
    }

    [Fact]
    public async Task GetTransactions_ReturnsAnEmptyListIfNoTransactions()
    {
        var (service, _) = Arrange(new List<Transaction> {
            NewTransaction(1,2,1,"2")
        });
        var result = await service.GetTransactions(2,"3", null, null,null);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Deposit_AddsDepositAndDepositTransactionWithValidCustomerIdAndAmountVM()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 0m, 1,false));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Deposit("something", NewAmountVM(1, 100));

        Assert.True(result.Succeeded);
        await using var verify = db.CreateContext();
        var card = await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1);
        Assert.Equal(100m, card.Balance);
    }

    [Fact]
    public async Task Deposit_IsSuccessfulIfCardBlocked()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 500m, 1, true));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Deposit("something", NewAmountVM(1, 100));
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Deposit_ReturnsNotFoundIfCardInvalid()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Deposit("something", NewAmountVM(id: 99));

        Assert.Equal(ServiceError.NotFound, result.Error);
        await using var verify = db.CreateContext();
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Withdraw_RemovesAmountFromBalanceAndAddsWithdrawalTransactionWithValidData()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 500m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(1, 100));

        Assert.True(result.Succeeded);
        await using var verify = db.CreateContext();
        Assert.Equal(400m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
        var transaction = await verify.Transactions.AsNoTracking().SingleAsync();
        Assert.Equal((int)TransactionTypeEnum.Withdraw, transaction.TransactionTypeId);
        Assert.Equal(100m, transaction.Amount);
        Assert.Equal(400m, transaction.BalanceAfter);
    }

    [Fact]
    public async Task Withdraw_IsUnsuccessfulIfCardBlocked()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 500m, 1, true));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(amount:10M));
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Withdraw_ReturnsNotFoundIfCardNotOwned()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 500m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("someone-else", NewAmountVM(1, 100));

        Assert.Equal(ServiceError.NotFound, result.Error);
        await using var verify = db.CreateContext();
        Assert.Equal(500m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
    }

    [Fact]
    public async Task Withdraw_ReturnsInsufficientFundsIfBalanceTooLow()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 50m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(1, 100));

        Assert.Equal(ServiceError.InsufficientFunds, result.Error);
        await using var verify = db.CreateContext();
        Assert.Equal(50m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
    }

    [Fact]
    public async Task Withdraw_SucceedsIfAmountEqualToLimit()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 5000m, 1, false, 100M));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(1, 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Withdraw_NotSuccessfulIfAmountOverLimit()
    {
        using var db = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "123456789", "something", 5000m, 1, false, 100M));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(1, 100.01M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }

    [Fact]
    public async Task Transfer_SucceedsWithValidData()
    {
        using var db = await SqliteTestDatabase.CreateAsync( new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result.Succeeded);
        await using var verify = db.CreateContext();
        var cards = await verify.Cards.AsNoTracking().ToListAsync();
        Assert.Equal(400m, cards.Single(c => c.Id == 1).Balance);
        Assert.Equal(100m, cards.Single(c => c.Id == 2).Balance);
        Assert.Equal(2, await verify.Transactions.CountAsync());
    }

    [Fact]
    public async Task Transfer_IsSuccessfulToBlockedCard()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1, true));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Transfer_IsSuccessfulIfAmountEqualToLimit()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1, false, 100M),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1, false));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfAmountOverLimit()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1, false, 100M),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1, false));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100.01M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }


    [Fact]
    public async Task Transfer_IsNotSuccessfulIfRecipientCardIsBlocked()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 2, true));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.RecipientInactive, result.Error);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfSenderCardIsBlocked()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1,true),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 2));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.CardBlocked, result.Error);
    }


    [Fact]
    public async Task Transfer_ReturnsNotFoundIfSourceCardNotOwned()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("someone-else", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.NotFound, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsInsufficientFundsAndChangesNeitherBalance()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 50m, 1),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.InsufficientFunds, result.Error);
        await using var verify = db.CreateContext();
        var cards = await verify.Cards.AsNoTracking().ToListAsync();
        Assert.Equal(50m, cards.Single(c => c.Id == 1).Balance);
        Assert.Equal(0m, cards.Single(c => c.Id == 2).Balance);
    }

    [Fact]
    public async Task Transfer_ReturnsRecipientInactiveIfRecipientClosed()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 2));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.RecipientInactive, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsCardBlockedIfCardBlockedAndInsufficientFunds()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1, true),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 1000M));

        Assert.Equal(ServiceError.CardBlocked, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsCardLimitExceededIfOverLimitAndInsufficientFundsq()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            new SqliteTestDatabase.CardSeed(1, "123456789", "sender", 500m, 1, false, 150M),
            new SqliteTestDatabase.CardSeed(2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 1000M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }
}