using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Card;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Core.Services.Transactions;
using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

[Collection("Database")]
public class CardServiceTests(BankingWebApplicationFactory factory):IAsyncLifetime
{
    private readonly BankingWebApplicationFactory _factory = factory;
    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static ChangePinVM NewChangePin(int cardId = 1) => new() { Id = cardId, OldPin = "1234", NewPin = "5678", ConfirmNewPin = "5678" };

    // Seeds one card for customer-1 in the real test database and returns its id.
    private async Task<int> SeedOwnedCardAsync(ApplicationDbContext context, CardStatusEnum status = CardStatusEnum.Active, decimal balance = 0M, bool isBlocked = false, string? pinPlain = null)
    {
        await new SeedData(_factory).CreateAsync(context, new SeedData.CardSeed("12345678", "customer-1", balance, (int)status, isBlocked));
        var card = await context.Cards.SingleAsync(c => c.UserId == "customer-1");
        if (pinPlain is not null)
        {
            card.PinNumber = new PasswordHasher<Customer>().HashPassword(new Customer { Id = "customer-1" }, pinPlain);
            await context.SaveChangesAsync();
        }
        return card.Id;
    }

    [Fact]
    public async Task GetAllCardsByCustomerId_ReturnsOnlyThatCustomersCards()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context, [
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, true), 
            new SeedData.CardSeed("87654321", "customer-2", 500M, (int)CardStatusEnum.Active, true),
            new SeedData.CardSeed("11112222", "customer-1", 100M, (int)CardStatusEnum.Active, true) ]);

        var result = await new CardsService(context, Mapper, Mock.Of<IPasswordHasher<Customer>>()).GetAllCardsByCustomerId("customer-1");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
        Assert.All(result, c => Assert.Equal(4, c.CardNumber.Length)); // profile maps to last 4 digits        
    }

    [Fact]
    public async Task GetCardByCustomerAndCardId_ReturnsNoCardsIfCustomerDoesNotOwnCard()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, true)
        );

        // Act
        var result = await new CardsService(context, Mapper, Mock.Of<IPasswordHasher<Customer>>()).GetCardByCustomerAndCardId("something", 1);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateCard_CreatesAccountIfNotExists()
    {
        // Arrange: a customer with no accounts yet
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Act
        var result = await new CardsService(context, Mapper, new PasswordHasher<Customer>()).CreateCard(customer.Id);

        // Assert
        Assert.NotNull(result);
        Assert.True(await context.Accounts.AnyAsync(a => a.UserId == customer.Id));
    }

    [Fact]
    public async Task CreateCard_ThrowsIfUserNotFound()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, true)
        );

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => new CardsService(context, Mapper, Mock.Of<IPasswordHasher<Customer>>()).CreateCard("non-existent-user"));
    }

    [Fact]
    public async Task UpdatePin_SucceedsWithCorrectPin()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await SeedOwnedCardAsync(context, pinPlain: "1234");
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());

        // Act
        var result = await service.UpdatePin("customer-1", cardId, NewChangePin(cardId));

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdatePin_ReturnsNotFoundIfCardNotOwned()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, true)
        );

        // Act & Assert
        Assert.Equal(ServiceError.NotFound, (await new CardsService(context, Mapper, Mock.Of<IPasswordHasher<Customer>>()).UpdatePin("something", 1, NewChangePin())).Error);
    }

    [Fact]
    public async Task UpdatePin_ReturnsWrongPinIfCurrentPinIncorrect()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await SeedOwnedCardAsync(context, pinPlain: "0000");
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());

        // Act & Assert
        Assert.Equal(ServiceError.WrongPin, (await service.UpdatePin("customer-1", cardId, NewChangePin(cardId))).Error);
    }

    [Fact]
    public async Task UpdatePin_ReturnsCardInactiveIfCardIsInactive()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await SeedOwnedCardAsync(context, CardStatusEnum.Inactive, pinPlain: "0000");
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());

        // Act & Assert
        Assert.Equal(ServiceError.CardInactive, (await service.UpdatePin("customer-1", cardId, NewChangePin(cardId))).Error);
    }

    [Fact]
    public async Task DeleteCard_SucceedsWithZeroBalance()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, false)
        );
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());
        var result = await service.DeleteCard("customer-1", 1);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task DeleteCard_ReturnsNotFoundIfCardNotOwned()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await SeedOwnedCardAsync(context);
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());

        // Act & Assert
        Assert.Equal(ServiceError.NotFound, (await service.DeleteCard("something", cardId)).Error);
    }

    [Fact]
    public async Task DeleteCard_ReturnsCardInactiveIfAlreadyClosed()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await SeedOwnedCardAsync(context, CardStatusEnum.Inactive);
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());

        // Act & Assert
        Assert.Equal(ServiceError.CardInactive, (await service.DeleteCard("customer-1", cardId)).Error);
    }

    [Fact]
    public async Task DeleteCard_ReturnsHasBalanceIfBalanceNotZero()
    {
        // Arrange

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 100M, (int)CardStatusEnum.Active, false)
        );
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());
        var cardId = await context.Cards.Where(c => c.UserId == "customer-1").Select(c => c.Id).SingleAsync();

        // Act & Assert
        Assert.Equal(ServiceError.HasBalance, (await service.DeleteCard("customer-1", cardId)).Error);
    }

    // Needs a real schema: the mocked context has no indexes, so it would accept the duplicate.
    [Fact]
    public async Task SaveCard_WithDuplicateCardNumber_IsRejectedByUniqueIndex()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context, new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, false));
        
        context.Cards.Add(new Card
        {
            CardNumber = (await context.Cards.SingleAsync()).CardNumber, 
            AccountNumber = "87654321",     
            StatusTypeId = (int)CardStatusEnum.Active,
            CreatedDateTime = DateTime.UtcNow,
            Balance = 0M,
            UserId = "customer-1",
            AccountId = 1
        });
    
        // Act & Assert
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task DeleteCard_ReturnsSuccessIfCardNotBlocked()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context, new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, false));
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());
        var result = await service.BlockCard("customer-1", 1);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task BlockCard_ReturnsBlockedIfCardAlreadyBlocked()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var cardId = await SeedOwnedCardAsync(context, isBlocked: true);
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());

        Assert.Equal(ServiceError.CardBlocked, (await service.BlockCard("customer-1", cardId)).Error);
    }

    [Fact]
    public async Task BlockCard_ReturnsInactiveIfCardInactive()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Inactive, false)
        );

        Assert.Equal(ServiceError.CardInactive, (await new CardsService(context, Mapper, new PasswordHasher<Customer>()).BlockCard("customer-1", 1)).Error);
    }


    [Fact]
    public async Task UpdateCardLimit_RejectsValueLessThanOnePound()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 0M, (int)CardStatusEnum.Active, false, 100M)
        );
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());
        var result = await service.UpdateCardLimit("customer-1", 1, new CardLimitVM { NewLimit = 0.5M });
        Assert.Equal(ServiceError.Invalid, result.Error);
    }

    [Fact]
    public async Task UpdateCardLimit_RejectsValueMoreThanTenThousand()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context,
            new SeedData.CardSeed("12345678", "customer-1", 100M, (int)CardStatusEnum.Active, false)
        );
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());
        var result = await service.UpdateCardLimit("customer-1", 1, new CardLimitVM { NewLimit = 10001M });
        Assert.Equal(ServiceError.Invalid, result.Error);
    }

    [Fact]
    public async Task UnblockCard_AllowsWithdrawalAgain()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await new SeedData(_factory).CreateAsync(context, new SeedData.CardSeed("12345678", "customer-1", 500M, (int)CardStatusEnum.Active, true));
        var cardId = await context.Cards.Where(c => c.UserId == "customer-1").Select(c => c.Id).SingleAsync();
        var service = new CardsService(context, Mapper, new PasswordHasher<Customer>());
        var transactions = new TransactionsService(context, Mapper);

        var blocked = await transactions.Withdraw("customer-1", new AmountVM { Id = cardId, Amount = 10M });
        Assert.Equal(ServiceError.CardBlocked, blocked.Error);

        Assert.True((await service.UnblockCard("customer-1", cardId)).Succeeded);

        var unblocked = await transactions.Withdraw("customer-1", new AmountVM { Id = cardId, Amount = 10M });
        Assert.True(unblocked.Succeeded);
    }
}

