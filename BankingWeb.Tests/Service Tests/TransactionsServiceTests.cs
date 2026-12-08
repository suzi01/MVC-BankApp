using AutoMapper;
using Microsoft.EntityFrameworkCore;
using MVC_BankApp.MappingProfiles;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Transaction;
using MVC_BankApp.Services.Cards;
using MVC_BankApp.Services.Transactions;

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
        IEnumerable<Transaction>? transaction = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var db = new Mock<ApplicationDbContext>(options);
        db.Setup(c => c.Transactions).Returns((transaction ?? Enumerable.Empty<Transaction>()).ToList().BuildMockDbSet().Object);
        db.Setup(c => c.Cards).Returns(new List<Card>().BuildMockDbSet().Object);

        var service = new TransactionsService(db.Object, Mapper);
        return (service, db);
    }

    private static AmountVM NewAmountVM(int id=1, int amount = 100) => new() { Id = id, Amount = amount };

    private static TransferVM NewTransferVM(int id = 1, string recipientAccount = "222222222", decimal amount = 100) =>
        new() { Id = id, RecipientAccount = recipientAccount, Amount = amount };

    [Fact]
    public async Task GetTransactions_RetunsAllCustomerTransactions()
    {
        var (service, db) = Arrange(new List<Transaction> {
            NewTransaction(1,2,1,"2"),
            NewTransaction(2,2,1,"2"),
            NewTransaction(3,3)
        });

        var result = await service.GetTransactions(2,"2");
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task GetTransactions_ReturnsAnEmptyListIfNoTransactions()
    {
        var (service, _) = Arrange(new List<Transaction> {
            NewTransaction(1,2,1,"2")
        });
        var result = await service.GetTransactions(2,"3");
        Assert.Empty(result);
    }

    [Fact]
    public async Task Deposit_AddsDepositAndDepositTransactionWithValidCustomerIdAndAmountVM()
    {
        using var db = await SqliteTestDatabase.CreateAsync((1, "123456789", "something", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Deposit("something", NewAmountVM(1, 100));

        Assert.True(result);
        await using var verify = db.CreateContext();
        var card = await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1);
        Assert.Equal(100m, card.Balance);
    }

    [Fact]
    public async Task Deposit_ReturnsFalseIfCardInvalid()
    {
        using var db = await SqliteTestDatabase.CreateAsync((1, "123456789", "something", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Deposit("something", NewAmountVM(id: 99));

        Assert.False(result);
        await using var verify = db.CreateContext();
        Assert.Empty(await verify.Transactions.ToListAsync());
    }

    [Fact]
    public async Task Withdraw_RemovesAmountFromBalanceAndAddsWithdrawalTransactionWithValidData()
    {
        using var db = await SqliteTestDatabase.CreateAsync((1, "123456789", "something", 500m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(1, 100));

        Assert.True(result);
        await using var verify = db.CreateContext();
        Assert.Equal(400m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
        var transaction = await verify.Transactions.AsNoTracking().SingleAsync();
        Assert.Equal((int)MVC_BankApp.Services.Transactions.TransactionType.Withdraw, transaction.TransactionTypeId);
        Assert.Equal(100m, transaction.Amount);
        Assert.Equal(400m, transaction.BalanceAfter);
    }

    [Fact]
    public async Task Withdraw_ReturnsFalseIfCardInvalid()
    {
        using var db = await SqliteTestDatabase.CreateAsync((1, "123456789", "something", 500m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("someone-else", NewAmountVM(1, 100));

        Assert.False(result);
        await using var verify = db.CreateContext();
        Assert.Equal(500m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
    }

    [Fact]
    public async Task Withdraw_ReturnsFalseIfInsufficientFunds()
    {
        using var db = await SqliteTestDatabase.CreateAsync((1, "123456789", "something", 50m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Withdraw("something", NewAmountVM(1, 100));

        Assert.False(result);
        await using var verify = db.CreateContext();
        Assert.Equal(50m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
    }

    [Fact]
    public async Task Trasnfer_ReturnsTrueWithValidData()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            (1, "123456789", "sender", 500m, 1),
            (2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        var result = await service.Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result);
        await using var verify = db.CreateContext();
        var cards = await verify.Cards.AsNoTracking().ToListAsync();
        Assert.Equal(400m, cards.Single(c => c.Id == 1).Balance);
        Assert.Equal(100m, cards.Single(c => c.Id == 2).Balance);
        Assert.Equal(2, await verify.Transactions.CountAsync());
    }

    [Fact]
    public async Task Transfer_ThrowsInvalidExceptionIfCardInvalid()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            (1, "123456789", "sender", 500m, 1),
            (2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.Transfer("someone-else", NewTransferVM(1, "222222222", 100)));
    }

    [Fact]
    public async Task Transfer_ThrowsExceptionIfInsufficientFunds()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            (1, "123456789", "sender", 50m, 1),
            (2, "222222222", "recipient", 0m, 1));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.Transfer("sender", NewTransferVM(1, "222222222", 100)));

        await using var verify = db.CreateContext();
        Assert.Equal(50m, (await verify.Cards.AsNoTracking().FirstAsync(c => c.Id == 1)).Balance);
    }

    [Fact]
    public async Task Transfer_ThrowsExceptionIfACardIsInactive()
    {
        using var db = await SqliteTestDatabase.CreateAsync(
            (1, "123456789", "sender", 500m, 1),
            (2, "222222222", "recipient", 0m, 2));
        await using var context = db.CreateContext();
        var service = new TransactionsService(context, Mapper);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.Transfer("sender", NewTransferVM(1, "222222222", 100)));
    }
}