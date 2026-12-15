using BankingWeb.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace BankingWeb.Tests.Service_Tests;

// Real SQLite database, needed for code that uses ExecuteUpdateAsync and transactions, which mocked contexts can't support.
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    private SqliteTestDatabase()
    {
        _connection.Open();
        Options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;
    }

    public DbContextOptions<ApplicationDbContext> Options { get; }

    public ApplicationDbContext CreateContext() => new(Options);

    public sealed record CardSeed(
        int CardId,
        string AccountNumber,
        string CustomerId,
        decimal Balance,
        int StatusId,
        bool IsBlocked = false,
        decimal Limit = 100M);

    public static async Task<SqliteTestDatabase> CreateAsync(
        params CardSeed[] cards)
    {
        var database = new SqliteTestDatabase();
        await using var seed = database.CreateContext();
        await seed.Database.EnsureCreatedAsync();

        foreach (var customerId in cards.Select(c => c.CustomerId).Distinct())
        {
            seed.Users.Add(new Customer
            {
                Id = customerId, FirstName = "Test", LastName = "User", Address1 = "1 Street",
                City = "City", Postcode = "AB1 2CD", DateOfBirth = new DateOnly(1990, 1, 1), DateCreated = DateTime.UtcNow
            });
        }
        foreach (var c in cards)
        {
            var account = new Account { Id = c.CardId, UserId = c.CustomerId, StatusTypeId = 1, CreatedAt = DateTime.UtcNow };
            seed.Accounts.Add(account);
            seed.Cards.Add(new Card
            {
                Id = c.CardId, AccountNumber = c.AccountNumber, CardNumber = $"{c.CardId:D16}", 
                StatusTypeId = c.StatusId, CreatedDateTime = DateTime.UtcNow, Balance = c.Balance,
                UserId = c.CustomerId, AccountId = account.Id, Account = account, IsBlocked = c.IsBlocked, Limit = c.Limit
            });
        }
        await seed.SaveChangesAsync();
        return database;
    }

    public void Dispose() => _connection.Dispose();
}
