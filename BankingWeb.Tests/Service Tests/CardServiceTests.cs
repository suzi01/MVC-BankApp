using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Card;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Core.Services.Transactions;
using BankingWeb.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

public class CardServiceTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static Card NewCard(int id, string ownerId, CardStatusEnum status = CardStatusEnum.Active, decimal balance = 100M, string pinNumber = "1234", bool isBlocked = false, decimal limit = 100M) => new()
    {
        Id = id,
        AccountNumber = "3242442",
        PinNumber = pinNumber,
        AccountId = 1,
        Balance = balance,
        CardNumber = "1111222233334444",
        StatusTypeId = (int)status,
        User = new Customer { Id = ownerId },
        IsBlocked = isBlocked,
        Limit = limit
    };

    private static ChangePinVM NewChangePin() => new() { Id = 1, OldPin = "1234", NewPin = "5678", ConfirmNewPin = "5678" };


    // Builds the service over a mocked context whose Cards set contains the given cards.
    // BuildMockDbSet (MockQueryable) makes the list usable with EF async operators like ToListAsync.
    private static (CardsService service, Mock<ApplicationDbContext> db) Arrange(
        IEnumerable<Card>? cards = null,
        IPasswordHasher<Customer>? hasher = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var db = new Mock<ApplicationDbContext>(options);
        db.Setup(c => c.Cards).Returns((cards ?? Enumerable.Empty<Card>()).ToList().BuildMockDbSet().Object);

        var service = new CardsService(db.Object, Mapper, hasher ?? Mock.Of<IPasswordHasher<Customer>>());
        return (service, db);
    }

    [Fact]
    public async Task GetAllCardsByCustomerId_ReturnsOnlyThatCustomersCards()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card>
        {
            NewCard(1, "something"),
            NewCard(2, "something", balance: 200M),
            NewCard(3, "someone-else", balance: 50M)
        });

        // Act
        var result = await service.GetAllCardsByCustomerId("something");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
        Assert.All(result, c => Assert.Equal(4, c.CardNumber.Length)); // profile maps to last 4 digits
    }

    [Fact]
    public async Task GetCardByCustomerAndCardId_ReturnsNoCardsIfCustomerDoesNotOwnCard()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(1, "someone-else") });

        // Act
        var result = await service.GetCardByCustomerAndCardId("something", 1);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task CreateCard_CreatesAccountIfNotExists()
    {
        // Arrange
        var customer = new Customer { Id = "something" };
        var (service, db) = Arrange();
        var mockSetUsers = new List<Customer> { customer }.BuildMockDbSet();
        mockSetUsers.Setup(m => m.FindAsync(It.IsAny<object[]>())).ReturnsAsync(customer);
        db.Setup(c => c.Users).Returns(mockSetUsers.Object);
        db.Setup(c => c.Accounts).Returns(new List<Account>().BuildMockDbSet().Object);

        // Act
        var result = await service.CreateCard("something");

        // Assert
        Assert.NotNull(result);
        db.Verify(c => c.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreateCard_ThrowsIfUserNotFound()
    {
        // Arrange
        var (service, db) = Arrange();
        db.Setup(c => c.Users).Returns(new List<Customer>().BuildMockDbSet().Object);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateCard("non-existent-user"));
    }

    [Fact]
    public async Task UpdatePin_SucceedsWithCorrectPin()
    {
        // Arrange
        var customer = new Customer { Id = "something" };
        var changePin = NewChangePin();
        var hasher = new PasswordHasher<Customer>();
        var (service, _) = Arrange(
            new List<Card> { NewCard(1, "something", pinNumber: hasher.HashPassword(customer, changePin.OldPin)) },
            hasher);

        // Act
        var result = await service.UpdatePin("something", 1, changePin);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdatePin_ReturnsNotFoundIfCardNotOwned()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(4, "something-else") });

        // Act & Assert
        Assert.Equal(ServiceError.NotFound, (await service.UpdatePin("something", 1, NewChangePin())).Error);
    }

    [Fact]
    public async Task UpdatePin_ReturnsWrongPinIfCurrentPinIncorrect()
    {
        // Arrange
        var customer = new Customer { Id = "something" };
        var hasher = new PasswordHasher<Customer>();
        var (service, _) = Arrange(
            new List<Card> { NewCard(1, "something", pinNumber: hasher.HashPassword(customer, "0000")) },
            hasher);

        // Act & Assert
        Assert.Equal(ServiceError.WrongPin, (await service.UpdatePin("something", 1, NewChangePin())).Error);
    }

    [Fact]
    public async Task UpdatePin_ReturnsCardInactiveIfCardIsInactive()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", CardStatusEnum.Inactive, pinNumber: "0000") });

        // Act & Assert
        Assert.Equal(ServiceError.CardInactive, (await service.UpdatePin("something", 1, NewChangePin())).Error);
    }

    [Fact]
    public async Task DeleteCard_SucceedsWithZeroBalance()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", balance: 0M, pinNumber: "0000") });

        // Act
        var result = await service.DeleteCard("something", 1);

        // Assert
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task DeleteCard_ReturnsNotFoundIfCardNotOwned()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(2, "something-else", pinNumber: "0000") });

        // Act & Assert
        Assert.Equal(ServiceError.NotFound, (await service.DeleteCard("something", 1)).Error);
    }

    [Fact]
    public async Task DeleteCard_ReturnsCardInactiveIfAlreadyClosed()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", CardStatusEnum.Inactive, pinNumber: "0000") });

        // Act & Assert
        Assert.Equal(ServiceError.CardInactive, (await service.DeleteCard("something", 1)).Error);
    }

    [Fact]
    public async Task DeleteCard_ReturnsHasBalanceIfBalanceNotZero()
    {
        // Arrange
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", balance: 100M, pinNumber: "0000") });

        // Act & Assert
        Assert.Equal(ServiceError.HasBalance, (await service.DeleteCard("something", 1)).Error);
    }

    // Needs a real schema: the mocked context has no indexes, so it would accept the duplicate.
    [Fact]
    public async Task SaveCard_WithDuplicateCardNumber_IsRejectedByUniqueIndex()
    {
        // Arrange: seed card 1, whose CardNumber is "0000000000000001"
        using var database = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "12345678", "customer-1", 0M, (int)CardStatusEnum.Active, false));
        await using var context = database.CreateContext();

        context.Cards.Add(new Card
        {
            CardNumber = "0000000000000001", // same as the seeded card
            AccountNumber = "87654321",      // different, so only CardNumber clashes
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
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", pinNumber: "0000", isBlocked: false) });
        var result = await service.BlockCard("something", 1);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task BlockCard_ReturnsBlockedIfCardAlreadyBlocked()
    {
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", pinNumber: "0000", isBlocked: true) });
        Assert.Equal(ServiceError.CardBlocked, (await service.BlockCard("something", 1)).Error);
    }

    [Fact]
    public async Task BlockCard_ReturnsErrorIfCardInactive()
    {
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", pinNumber: "0000", isBlocked: false, status: CardStatusEnum.Inactive) });
        Assert.Equal(ServiceError.CardInactive, (await service.BlockCard("something", 1)).Error);
    }

    [Fact]
    public async Task BlockCard_ReturnsInactiveIfCardInactive()
    {
        var (service, _) = Arrange(new List<Card> { NewCard(1, "something", pinNumber: "0000", isBlocked: false, status: CardStatusEnum.Inactive) });
        Assert.Equal(ServiceError.CardInactive, (await service.BlockCard("something", 1)).Error);
    }


    [Fact]
    public async Task UpdateCardLimit_RejectsValueLessThanOnePound()
    {
        var (service, _) = Arrange(new List<Card>{ NewCard(1, "something", pinNumber: "0000", isBlocked: false, limit: 100M) });
        var result = await service.UpdateCardLimit("something", 1, new CardLimitVM { NewLimit = 0.5M });
        Assert.Equal(ServiceError.Invalid, result.Error);
    }

    [Fact]
    public async Task UpdateCardLimit_RejectsValueMoreThanTenThousand()
    {
        var (service, _) = Arrange(new List<Card>{ NewCard(1, "something", pinNumber: "0000", isBlocked: false, limit: 100M) });
        var result = await service.UpdateCardLimit("something", 1, new CardLimitVM { NewLimit = 10001M });
        Assert.Equal(ServiceError.Invalid, result.Error);
    }

    [Fact]
    public async Task UnblockCard_AllowsWithdrawalAgain()
    {
        using var database = await SqliteTestDatabase.CreateAsync(new SqliteTestDatabase.CardSeed(1, "12345678", "customer-1", 500M, 1, true));
        await using var context = database.CreateContext();
        var hasher = new PasswordHasher<Customer>();
        var service = new CardsService(context, Mapper, hasher);
        var transactions = new TransactionsService(context, Mapper);
        
        var blocked = await transactions.Withdraw("customer-1", new AmountVM{ Id = 1, Amount = 10M });
        Assert.Equal(ServiceError.CardBlocked, blocked.Error);
        
        Assert.True((await service.UnblockCard("customer-1", 1)).Succeeded);
        
        var unblocked = await transactions.Withdraw("customer-1", new AmountVM{ Id = 1, Amount = 10M });
        Assert.True(unblocked.Succeeded);
    }
}

