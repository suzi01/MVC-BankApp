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

    private async Task SeedTransactionsAsync(int cardId, int count)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var card = await db.Cards.SingleAsync(c => c.Id == cardId);
        for (var i = 0; i < count; i++)
        {
            db.Transactions.Add(new Transaction
            {
                TransactionTypeId = (int)TransactionTypeEnum.Deposit,
                TransactionDate = DateTime.UtcNow,
                Description = "Test",
                Amount = 100,
                BalanceAfter = 100,
                Card = card,
                CardId = cardId
            });
        }
        await db.SaveChangesAsync();
    }

    private async Task<decimal> BalanceAsync(int cardId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return (await db.Cards.AsNoTracking().SingleAsync(c => c.Id == cardId)).Balance;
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
        await SeedTransactionsAsync(cardId: 2, count: 2);
        await SeedTransactionsAsync(cardId: 3, count: 1);

        var result = await NewService().GetTransactions(2, "2", null, null, null);

        Assert.NotNull(result);
        Assert.Equal(2, result.Items.Count());
    }

    [Fact]
    public async Task GetTransactions_ReturnsAnEmptyListIfNoTransactions()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "2", 0m, 1),
            new SeedData.CardSeed("222222222", "3", 0m, 1));
        await SeedTransactionsAsync(cardId: 1, count: 1);

        var result = await NewService().GetTransactions(1, "3", null, null, null);

        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task Deposit_AddsDepositAndDepositTransactionWithValidCustomerIdAndAmountVM()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 0m, 1));

        var result = await NewService().Deposit("something", NewAmountVM(1, 100));

        Assert.True(result.Succeeded);
        Assert.Equal(100m, await BalanceAsync(1));
    }

    [Fact]
    public async Task Deposit_IsSuccessfulIfCardBlocked()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 500m, 1, IsBlocked: true));

        var result = await NewService().Deposit("something", NewAmountVM(1, 100));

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

        var result = await NewService().Withdraw("something", NewAmountVM(1, 100));

        Assert.True(result.Succeeded);
        Assert.Equal(400m, await BalanceAsync(1));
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

        var result = await NewService().Withdraw("someone-else", NewAmountVM(1, 100));

        Assert.Equal(ServiceError.NotFound, result.Error);
        Assert.Equal(500m, await BalanceAsync(1));
    }

    [Fact]
    public async Task Withdraw_ReturnsInsufficientFundsIfBalanceTooLow()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 50m, 1));

        var result = await NewService().Withdraw("something", NewAmountVM(1, 100));

        Assert.Equal(ServiceError.InsufficientFunds, result.Error);
        Assert.Equal(50m, await BalanceAsync(1));
    }

    [Fact]
    public async Task Withdraw_SucceedsIfAmountEqualToLimit()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 5000m, 1, Limit: 100M));

        var result = await NewService().Withdraw("something", NewAmountVM(1, 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Withdraw_NotSuccessfulIfAmountOverLimit()
    {
        await ArrangeAsync(new SeedData.CardSeed("123456789", "something", 5000m, 1, Limit: 100M));

        var result = await NewService().Withdraw("something", NewAmountVM(1, 100.01M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }

    [Fact]
    public async Task Transfer_SucceedsWithValidData()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result.Succeeded);
        Assert.Equal(400m, await BalanceAsync(1));
        Assert.Equal(100m, await BalanceAsync(2));
        Assert.Equal(2, (await SavedTransactionsAsync()).Count);
    }

    [Fact]
    public async Task Transfer_IsSuccessfulToBlockedCard()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1, IsBlocked: true));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Transfer_IsSuccessfulIfAmountEqualToLimit()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, Limit: 100M),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfAmountOverLimit()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, Limit: 100M),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100.01M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfRecipientCardIsBlocked()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 2, IsBlocked: true));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.RecipientInactive, result.Error);
    }

    [Fact]
    public async Task Transfer_IsNotSuccessfulIfSenderCardIsBlocked()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, IsBlocked: true),
            new SeedData.CardSeed("222222222", "recipient", 0m, 2));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.CardBlocked, result.Error);
    }


    [Fact]
    public async Task Transfer_ReturnsNotFoundIfSourceCardNotOwned()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("someone-else", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.NotFound, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsInsufficientFundsAndChangesNeitherBalance()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 50m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.InsufficientFunds, result.Error);
        Assert.Equal(50m, await BalanceAsync(1));
        Assert.Equal(0m, await BalanceAsync(2));
    }

    [Fact]
    public async Task Transfer_ReturnsRecipientInactiveIfRecipientClosed()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1),
            new SeedData.CardSeed("222222222", "recipient", 0m, 2));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 100));

        Assert.Equal(ServiceError.RecipientInactive, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsCardBlockedIfCardBlockedAndInsufficientFunds()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, IsBlocked: true),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 1000M));

        Assert.Equal(ServiceError.CardBlocked, result.Error);
    }

    [Fact]
    public async Task Transfer_ReturnsCardLimitExceededIfOverLimitAndInsufficientFundsq()
    {
        await ArrangeAsync(
            new SeedData.CardSeed("123456789", "sender", 500m, 1, Limit: 150M),
            new SeedData.CardSeed("222222222", "recipient", 0m, 1));

        var result = await NewService().Transfer("sender", NewTransferVM(1, "222222222", 1000M));

        Assert.Equal(ServiceError.LimitExceeded, result.Error);
    }
}