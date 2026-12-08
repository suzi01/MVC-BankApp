using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MVC_BankApp.Data;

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

    public static async Task<SqliteTestDatabase> CreateAsync(
        params (int cardId, string accountNumber, string customerId, decimal balance, int statusId)[] cards)
    {
        var database = new SqliteTestDatabase();
        await using var seed = database.CreateContext();
        await seed.Database.EnsureCreatedAsync();

        foreach (var customerId in cards.Select(c => c.customerId).Distinct())
        {
            seed.Users.Add(new Customer
            {
                Id = customerId, FirstName = "Test", LastName = "User", Address1 = "1 Street",
                City = "City", Postcode = "AB1 2CD", DateOfBirth = new DateOnly(1990, 1, 1), DateCreated = DateTime.UtcNow
            });
        }
        foreach (var c in cards)
        {
            var account = new Account { Id = c.cardId, UserId = c.customerId, StatusTypeId = 1, CreatedAt = DateTime.UtcNow };
            seed.Accounts.Add(account);
            seed.Cards.Add(new Card
            {
                Id = c.cardId, AccountNumber = c.accountNumber, CardNumber = $"{c.cardId:D16}",
                StatusTypeId = c.statusId, CreatedDateTime = DateTime.UtcNow, Balance = c.balance,
                UserId = c.customerId, AccountId = account.Id, Account = account
            });
        }
        await seed.SaveChangesAsync();
        return database;
    }

    public void Dispose() => _connection.Dispose();
}
