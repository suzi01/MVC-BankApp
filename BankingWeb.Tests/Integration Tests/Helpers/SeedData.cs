using BankingWeb.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;


namespace BankingWeb.Tests.Integration_Tests.Helpers;

public class SeedData(WebApplicationFactory<Program> factory)
{
    public const string SeededCustomerId = "408aa945-3d84-4421-8342-7269ec64d949";
    private readonly PasswordHasher<Customer> _hasher = new();
    
    public async Task<Card> SeedCardAsync(string cardNumber = "12345678", string accountNumber = "123422121", string? pin = null, decimal balance = 100M )
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var account = new Account { UserId = SeededCustomerId, StatusTypeId = 1, CreatedAt = DateTime.UtcNow };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        var card = new Card
        {
            AccountId = account.Id,
            AccountNumber = accountNumber,
            CardNumber = cardNumber,
            CreatedDateTime = DateTime.Now,
            StatusTypeId = 1,
            Balance = balance,
            PinNumber = pin ?? string.Empty,
            UserId = SeededCustomerId
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return card;
    }
    
    public async Task<Customer> SeedCustomerAsync(
        DateOnly? dateOfBirth = null,
        string password = "Password123", 
        string email = "test@mail.com",
        string username = "userName",
        string phoneNumber = "",
        string firstname = "Tom",
        string lastname = "Harris",
        string address1 = "123 Main Ave",
        string address2 = "Birmingham Rd",
        string city = "London",
        string postcode = "LN 1HY"
        )
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHash = _hasher.HashPassword(null, password);

        var customer = new Customer { 
            Id = Guid.NewGuid().ToString(),
            Email = email,
            NormalizedEmail = email.ToUpper(),
            NormalizedUserName = username.ToUpper(),
            UserName = username,
            PhoneNumber = phoneNumber,
            ConcurrencyStamp = "75516df1-0e90-4922-955c-83134e02f884",
            SecurityStamp = "b4722161-8dcc-4541-a573-0639fd292ec4",
            PasswordHash = passwordHash,
            EmailConfirmed = true,
            LockoutEnabled = true,
            FirstName = firstname,
            LastName = lastname,
            DateOfBirth = dateOfBirth ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Address1 = address1,
            Address2 = address2,
            City = city,
            Postcode = postcode
        };
        db.Users.Add(customer);
        await db.SaveChangesAsync();
        return customer;
    }
}