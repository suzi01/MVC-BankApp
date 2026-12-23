using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Transaction;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Transactions;
using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests.Helpers;

namespace BankingWeb.Tests.Service_Tests;

[Collection("Database")]
public class TransactionsServiceTests(BankingWebApplicationFactory factory) : IAsyncLifetime
{
    private readonly BankingWebApplicationFactory _factory = factory;
    private readonly IServiceScope _scope = factory.Services.CreateScope();

    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync()
    {
        _scope.Dispose();
        return Task.CompletedTask;
    }

    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private TransactionsService NewService() =>
        new(_scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), Mapper);

    private async Task ArrangeAsync(params SeedData.CardSeed[] cards)
    {
        using var scope = _factory.Services.CreateScope();
        await new SeedData(_factory).CreateAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(), cards);
    }

    private async Task SeedTransactionsAsync(string accountNumber, int count, int transactionType = (int)TransactionTypeEnum.Deposit, decimal amount = 100, decimal balanceAfter = 100, DateTime? date = null, string description = "Test")
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var card = await db.Cards.SingleAsync(c => c.AccountNumber == accountNumber);
        for (var i = 0; i < count; i++)
        {
            db.Transactions.Add(new Transaction
            {
                TransactionTypeId = transactionType,
                TransactionDate = date ?? DateTime.UtcNow,
                Description = description,
                Amount = amount,
                BalanceAfter = balanceAfter,
                Card = card,
                CardId = card.Id
            });
        }
        await db.SaveChangesAsync();
    }

    private async Task<int> CardIdAsync(string accountNumber)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Cards.AsNoTracking().Where(c => c.AccountNumber == accountNumber).Select(c => c.Id).SingleAsync();
    }

    private async Task<decimal> BalanceAsync(string accountNumber)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Cards.AsNoTracking().SingleAsync(c => c.AccountNumber == accountNumber)).Balance;
    }

    private async Task<List<Transaction>> SavedTransactionsAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Transactions.AsNoTracking().ToListAsync();
    }

    private static AmountVM NewAmountVM(int id=1, decimal amount = 100) => new() { Id = id, Amount = amount };

    private static TransferVM NewTransferVM(int id = 1, string recipientAccount = "222222222", decimal amount = 100) =>
        new() { Id = id, RecipientAccount = recipientAccount, Amount = amount };

    [Fact]
    public async Task GetTransactions_ReturnsAllCustomerTransactions()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 0m, 1),
            new SeedData.CardSeed("222222222", "2", 0m, 1),
            new SeedData.CardSeed("333333333", "3", 0m, 1));
        await SeedTransactionsAsync("222222222", count: 2);
        await SeedTransactionsAsync("333333333", count: 1);

        var result = await NewService().GetTransactions(await CardIdAsync("222222222"), 1, "2", null, null, null);

        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count());
    }

    [Fact]
    public async Task GetTransactions_ReturnsAnEmptyListIfNoTransactions()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 0m, 1),
            new SeedData.CardSeed("222222222", "2", 0m, 1),
            new SeedData.CardSeed("333333333", "3", 400m, 1));
        await SeedTransactionsAsync("222222222", count: 1);

        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, null, null);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Deposit_AddsDepositAndDepositTransactionWithValidCustomerIdAndAmountVM()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 0m, 1));

        var result = await NewService().Deposit("something", NewAmountVM(await CardIdAsync("123456789"), 100));

        Assert.True(result.Succeeded);
        Assert.Equal(100m, await BalanceAsync("123456789"));
    }

    [Fact]
    public async Task Deposit_IsSuccessfulIfCardBlocked()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 500m, 1, IsBlocked: true));

        var result = await NewService().Deposit("something", NewAmountVM(await CardIdAsync("123456789"), 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Deposit_ReturnsNotFoundIfCardInvalid()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 0m, 1));

        var result = await NewService().Deposit("something", NewAmountVM(id: 99));

        Assert.Equal(ServiceError.NotFound, result.Error);
        Assert.Empty(await SavedTransactionsAsync());
    }

    [Fact]
    public async Task Withdraw_RemovesAmountFromBalanceAndAddsWithdrawalTransactionWithValidData()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 500m, 1));

        var result = await NewService().Withdraw("something", NewAmountVM(await CardIdAsync("123456789"), 100));

        Assert.True(result.Succeeded);
        Assert.Equal(400m, await BalanceAsync("123456789"));
        var transaction = Assert.Single(await SavedTransactionsAsync());
        Assert.Equal((int)TransactionTypeEnum.Withdraw, transaction.TransactionTypeId);
        Assert.Equal(100m, transaction.Amount);
        Assert.Equal(400m, transaction.BalanceAfter);
    }

    [Fact]
    public async Task Withdraw_IsUnsuccessfulIfCardBlocked()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 500m, 1, IsBlocked: true));

        var result = await NewService().Withdraw("something", NewAmountVM(amount: 10M));

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task Withdraw_ReturnsNotFoundIfCardNotOwned()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 500m, 1));

        var result = await NewService().Withdraw("someone-else", NewAmountVM(await CardIdAsync("123456789"), 100));

        Assert.Equal(ServiceError.NotFound, result.Error);
        Assert.Equal(500m, await BalanceAsync("123456789"));
    }

    [Fact]
    public async Task Withdraw_ReturnsInsufficientFundsIfBalanceTooLow()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 50m, 1));

        var result = await NewService().Withdraw("something", NewAmountVM(await CardIdAsync("123456789"), 100));

        Assert.Equal(ServiceError.InsufficientFunds, result.Error);
        Assert.Equal(50m, await BalanceAsync("123456789"));
    }

    [Fact]
    public async Task Withdraw_SucceedsIfAmountEqualToLimit()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 5000m, 1, Limit: 100M));

        var result = await NewService().Withdraw("something", NewAmountVM(await CardIdAsync("123456789"), 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Withdraw_NotSuccessfulIfAmountOverLimit()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 5000m, 1, Limit: 100M));

        var result = await NewService().Withdraw("something", NewAmountVM(await CardIdAsync("123456789"), 100.01M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }

    [Fact]
    public async Task Transfer_SucceedsWithValidData()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.True(result.Succeeded);
        Assert.Equal(400m, await BalanceAsync("123456789"));
        Assert.Equal(100m, await BalanceAsync("222222222"));
        Assert.Equal(2, (await SavedTransactionsAsync()).Count);
    }

    [Fact]
    public async Task Transfer_IsSuccessfulToBlockedCard()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1, IsBlocked: true));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Transfer_IsSuccessfulIfAmountEqualToLimit()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, Limit: 100M),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfAmountOverLimit()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, Limit: 100M),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100.01M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfRecipientCardIsBlocked()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 2, IsBlocked: true));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.Equal(ServiceError.RecipientInactive, result.Error);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfSenderCardIsBlocked()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, IsBlocked: true),
            new SeedData.CardSeed("222222222", "recipient", 0m, 2));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.Equal(ServiceError.CardBlocked, result.Error);
    }


    [Fact]
    public async Task Transfer_ReturnsNotFoundIfSourceCardNotOwned()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("someone-else", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.Equal(ServiceError.NotFound, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsInsufficientFundsAndChangesNeitherBalance()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 50m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.Equal(ServiceError.InsufficientFunds, result.Error);
        Assert.Equal(50m, await BalanceAsync("123456789"));
        Assert.Equal(0m, await BalanceAsync("222222222"));
    }

    [Fact]
    public async Task Transfer_ReturnsRecipientInactiveIfRecipientClosed()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 2));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 100));

        Assert.Equal(ServiceError.RecipientInactive, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsCardBlockedIfCardBlockedAndInsufficientFunds()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, IsBlocked: true),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 1000M));

        Assert.Equal(ServiceError.CardBlocked, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsCardLimitExceededIfOverLimitAndInsufficientFunds()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, Limit: 150M),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(await CardIdAsync("123456789"), "222222222", 1000M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }

    [Fact]
    public async Task Transaction_HistoryCorrectlyFiltersByTransactionTypes()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1);
        await SeedTransactionsAsync("123456789", count: 1, 2, 50, 1000-50);

        var depositType = TransactionTypeEnum.Deposit;
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", depositType, null, null);

        Assert.NotNull(result);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task Transaction_HistoryCorrectlyFiltersByFromDate()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1);
        await SeedTransactionsAsync("123456789", count: 1, date: DateTime.UtcNow.AddDays(-2));
        var fromDate = DateTime.UtcNow.AddDays(-1);
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, fromDate, null);
        Assert.NotNull(result);
        Assert.Single(result.Items);
        Assert.All(result.Items, t => Assert.True(t.Date >= fromDate));
    }

    [Fact]
    public async Task Transaction_HistoryCorrectlyFiltersByToDate()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1);
        await SeedTransactionsAsync("123456789", count: 1, date: DateTime.UtcNow.AddDays(-2));
        await SeedTransactionsAsync("123456789", count: 1, date: DateTime.Today.AddHours(15));
        var toDate = DateTime.Today;
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, null, toDate);
        Assert.NotNull(result);
        Assert.Equal(3, result.Items.Count());
        Assert.All(result.Items, t => Assert.True(t.Date <= toDate.AddDays(1) ));
    }

    [Fact]
    public async Task Transaction_HistoryCorrectlyFiltersByDescription()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1, description: "Test");
        await SeedTransactionsAsync("123456789", count: 1, description: "Another");
        await SeedTransactionsAsync("123456789", count: 1, description: "TEST");
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, null, null, "test");
        Assert.Equal(2, result.Items.Count());
    }

    [Fact]
     public async Task Transaction_HistoryCorrectlyFiltersByDateAndType()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1);
        await SeedTransactionsAsync("123456789", count: 1, transactionType: (int)TransactionTypeEnum.Withdraw);
        var fromDate = DateTime.UtcNow.AddDays(-1);
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", TransactionTypeEnum.Withdraw, fromDate, null);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task Transaction_HistoryRejectsFromAfterTo()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1, description: "Test");
        await SeedTransactionsAsync("123456789", count: 1, description: "test");
        await SeedTransactionsAsync("123456789", count: 1, description: "TeSt");
        
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, DateTime.UtcNow, DateTime.UtcNow.AddDays(-1));
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Transaction_HistorySearchIsCaseInsensitive()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 1, description: "Test");
        await SeedTransactionsAsync("123456789", count: 1, description: "test");
        await SeedTransactionsAsync("123456789", count: 1, description: "TeSt");
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, null, null, "test");
        Assert.Equal(3, result.Items.Count());
    }


    [Fact]
    public async Task Transaction_HistoryReturnsCorrectTotalPages()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 15, transactionType: (int)TransactionTypeEnum.Deposit);
        await SeedTransactionsAsync("123456789", count: 3, transactionType: (int)TransactionTypeEnum.Withdraw);
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", TransactionTypeEnum.Withdraw, null, null);
        Assert.Equal(3, result.Items.Count());
        Assert.Equal(1, result.TotalPages);
    }

    // page clamping; 
    [Fact]
    public async Task Transaction_HistoryClampsPagesAt99()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 5);
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 99, "1", null, null, null);
        Assert.Equal(5, result.Items.Count());
    }

    [Fact]
    public async Task Transaction_HistoryClampsPagesAt0()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "1", 10000m, 1));
        await SeedTransactionsAsync("123456789", count: 5);
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 0, "1", null, null, null);
        Assert.Equal(5, result.Items.Count());
    }

    [Fact]
    public async Task Transaction_HistoryShowsNewestFirst()
    {
        var date = new DateTime(2027, 12,12, 0,0,0);
        await ArrangeAsync(new SeedData.CardSeed("123456789", "1", 10000m, 1));

        await SeedTransactionsAsync("123456789", count: 9);
        await SeedTransactionsAsync("123456789", count: 1, date: date);
        var result = await NewService().GetTransactions(await CardIdAsync("123456789"), 1, "1", null, null, null,"");
        Assert.Equal(10, result.Items.Count());
        Assert.Equal(date, result.Items.First().Date);
    }

    [Fact]
    public async Task Transaction_HistoryReturns404ForOtherCard()
    {
        await ArrangeAsync(new SeedData.CardSeed("987654321", "1", 10000m, 1));
        await SeedTransactionsAsync("987654321", count: 1); 
        
        var result =  await NewService().GetTransactions(await CardIdAsync("987654321"), 1, "2", null, null, null);
        Assert.Null(result);
    }

    
}