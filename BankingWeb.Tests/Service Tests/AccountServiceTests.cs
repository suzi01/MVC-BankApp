using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using BankingWeb.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MockQueryable.Moq;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

public class AccountServiceTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static Mock<UserManager<Customer>> UserManager() => new(Mock.Of<IUserStore<Customer>>(), null!, null!, null!, null!, null!, null!, null!, null!);
    private static Mock<SignInManager<Customer>> SignInManager(UserManager<Customer> u) => new(
        u,
        Mock.Of<IHttpContextAccessor>(),
        Mock.Of<IUserClaimsPrincipalFactory<Customer>>(),
        Options.Create(new IdentityOptions()),
        NullLogger<SignInManager<Customer>>.Instance,
        Mock.Of<IAuthenticationSchemeProvider>(),
        Mock.Of<IUserConfirmation<Customer>>());

    private static Customer NewCustomer(string id = "1", string email = "tester@localhost.com", string address2 = "") => new() 
    { 
        Id = id,
        Email = email,
        NormalizedEmail = email.ToUpper(),
        NormalizedUserName = email.ToUpper(),
        UserName = email,
        ConcurrencyStamp = "75516df1-0e90-4922-955c-83134e02f884",
        SecurityStamp = "b4722161-8dcc-4541-a573-0639fd292ec4",
        PasswordHash = "AQAAAAIAAYagAAAAENRlaLlZBPb6P6bNcVT9ABPgmiFAKSb9bHzdnrU3G3PJMi1uOhQse4rGnmKSyXTXNQ==",
        EmailConfirmed = true,
        FirstName = "James",
        LastName = "Brown",
        DateOfBirth = new DateOnly(1950, 12, 11),
        Address1 = "Beagel street",
        Address2 = address2,
        City = "London",
        Postcode = "LND 23P"
    };

    private static RegisterVM registerVM() => new()
    {
        FirstName = "James",
        LastName = "Brown",
        Email = "tester@localhost.com",
        Username = "tester@localhost.com",
        DateOfBirth = new DateOnly(1950, 12, 11),
        Password = "P@ssword1",
        ConfirmPassword = "P@ssword1",
        City = "London",
        Address1 = "Beagel street",
        Postcode = "LND 23P"
    };

    private static LoginVM LoginVm(string user = "tester@localhost.com", string password = "P@ssword1") => new()
    {
        Username = user,
        Password = password,
        RememberMe = true
    };

    private static UpdateDetailsVM UpdateVm(string email = "tester@localhost.com", string confirmEmail = "", string lastName = "Brown", string firstName = "James", string city = "London", string postcode = "SW1A 1AA", string address1 = "Beagel street", string? address2 = "") => new() {
        Email = email,
        ConfirmEmail = confirmEmail,
        LastName = lastName,
        FirstName = firstName,
        City = city,
        Address1 = address1,
        Postcode = postcode,
        Address2 = address2
    };

    private static (AccountsServices service, Mock<ApplicationDbContext> db) Arrange(
        Customer? customer = null,
        SignInResult? signInResult = null,
        IdentityResult? identityResult = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var db = new Mock<ApplicationDbContext>(options);
        var customers = customer is null ? new List<Customer>() : new List<Customer> { customer };
        db.Setup(c => c.Users).Returns(customers.BuildMockDbSet().Object);
        db.Setup(c => c.Accounts).Returns(new List<Account>().BuildMockDbSet().Object);
        
        var userManager = UserManager();
        userManager.Setup(u => u.CreateAsync(It.IsAny<Customer>(), It.IsAny<string>())).ReturnsAsync(identityResult ?? IdentityResult.Success);

        var signInManager = SignInManager(userManager.Object);
        signInManager
            .Setup(s => s.PasswordSignInAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .ReturnsAsync(signInResult ?? SignInResult.Failed);
        
        var service = new AccountsServices(userManager.Object,signInManager.Object,db.Object, Mapper);
        return (service, db);
    }

    [Fact]
    public async Task RegisterNewCustomerAndAccount_ReturnsSuccessWithValidModel()
    {
        var (service, _) = Arrange(NewCustomer("2"), SignInResult.Success);

        var result = await service.RegisterNewCustomerAndAccount(registerVM());
        Assert.NotNull(result);
        Assert.True(result.Succeeded);
    }


    [Fact]
    public async Task Login_ReturnsSuccessIfCustomerExists()
    {
        var (service, _) = Arrange(NewCustomer("3"), SignInResult.Success);
        var result = await service.LoginUser(LoginVm());
        Assert.NotNull(result);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Login_ReturnsFailIfWrongPassword()
    {
        var (service, _) = Arrange(NewCustomer("3"), SignInResult.Failed);
        var result = await service.LoginUser(LoginVm(password: "wrong"));
        Assert.NotNull(result);
        Assert.False(result.Succeeded);
    }

    // UpdateUserDetails tests use a real SQLite database and a real UserManager,
    // so they can check what was actually saved rather than just Succeeded.
    private sealed class RealIdentity : IDisposable
    {
        public required SqliteTestDatabase Database { get; init; }
        public required ApplicationDbContext Context { get; init; }
        public required AccountsServices Service { get; init; }

        public async Task<Customer> Reload(string id)
        {
            await using var fresh = Database.CreateContext();
            return await fresh.Users.AsNoTracking().SingleAsync(u => u.Id == id);
        }

        public void Dispose()
        {
            Context.Dispose();
            Database.Dispose();
        }
    }

    private static async Task<RealIdentity> ArrangeWithDatabase(params Customer[] customers)
    {
        var database = await SqliteTestDatabase.CreateAsync();
        await using (var seed = database.CreateContext())
        {
            foreach (var c in customers) c.DateCreated = DateTime.UtcNow;
            seed.Users.AddRange(customers);
            await seed.SaveChangesAsync();
        }

        var context = database.CreateContext();
        var userManager = new UserManager<Customer>(
            new UserStore<Customer>(context),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<Customer>(),
            [], [],
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<Customer>>.Instance);
        var signInManager = SignInManager(userManager);
        var service = new AccountsServices(userManager, signInManager.Object, context, Mapper);
        return new RealIdentity { Database = database, Context = context, Service = service };
    }

    [Fact]
    public async Task UpdateUserDetails_SavesAllEditableFields()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("5"));

        var result = await env.Service.UpdateUserDetails("5", UpdateVm(firstName: "Jim", lastName: "Green",
            city: "Leeds", postcode: "LS1 4AP", address1: "1 New Road", address2: "Flat 2"));

        Assert.True(result.Succeeded);
        var saved = await env.Reload("5");
        Assert.Equal("Jim", saved.FirstName);
        Assert.Equal("Green", saved.LastName);
        Assert.Equal("Leeds", saved.City);
        Assert.Equal("LS1 4AP", saved.Postcode);
        Assert.Equal("1 New Road", saved.Address1);
        Assert.Equal("Flat 2", saved.Address2);
    }

    [Fact]
    public async Task UpdateUserDetails_AcceptsUnchangedEmailWithoutConfirmation()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("5"));

        var result = await env.Service.UpdateUserDetails("5", UpdateVm(firstName: "Jim", confirmEmail: ""));

        Assert.True(result.Succeeded);
        var saved = await env.Reload("5");
        Assert.Equal("Jim", saved.FirstName);
        Assert.Equal("tester@localhost.com", saved.Email);
    }

    [Fact]
    public async Task UpdateUserDetails_ChangesEmailWhenConfirmed()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("5"));

        var result = await env.Service.UpdateUserDetails("5", UpdateVm(email: "new@email.com", confirmEmail: "new@email.com"));

        Assert.True(result.Succeeded);
        var saved = await env.Reload("5");
        Assert.Equal("new@email.com", saved.Email);
        Assert.Equal("NEW@EMAIL.COM", saved.NormalizedEmail);
    }

    [Fact]
    public async Task UpdateUserDetails_FailsIfChangedEmailNotConfirmed()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("6"));

        var result = await env.Service.UpdateUserDetails("6", UpdateVm(email: "new@email.com", confirmEmail: "other@email.com", firstName: "Jim"));

        Assert.Equal(ServiceError.EmailMismatch, result.Error);
        var saved = await env.Reload("6");
        Assert.Equal("tester@localhost.com", saved.Email);
        Assert.Equal("James", saved.FirstName);
    }

    [Fact]
    public async Task UpdateUserDetails_FailsDuplicateEmail()
    {
        using var env = await ArrangeWithDatabase(
            NewCustomer("5"),
            NewCustomer("6", email: "taken@localhost.com"));

        var result = await env.Service.UpdateUserDetails("5", UpdateVm(email: "taken@localhost.com", confirmEmail: "taken@localhost.com"));

        Assert.Equal(ServiceError.EmailTaken, result.Error);
        var saved = await env.Reload("5");
        Assert.Equal("tester@localhost.com", saved.Email);
    }

    [Fact]
    public async Task UpdateUserDetails_CanClearAddress2()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("7", address2: "something"));

        var result = await env.Service.UpdateUserDetails("7", UpdateVm(address2: null));

        Assert.True(result.Succeeded);
        var saved = await env.Reload("7");
        Assert.True(string.IsNullOrEmpty(saved.Address2));
    }

    [Fact]
    public async Task UpdateUserDetails_DoesNotChangeUserNameOrDateOfBirth()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("8"));

        await env.Service.UpdateUserDetails("8", UpdateVm(firstName: "Jim"));

        var saved = await env.Reload("8");
        Assert.Equal("tester@localhost.com", saved.UserName);
        Assert.Equal(new DateOnly(1950, 12, 11), saved.DateOfBirth);
    }

    [Fact]
    public async Task UpdateUserDetails_ReturnsNotFoundForUnknownId()
    {
        using var env = await ArrangeWithDatabase(NewCustomer("5"));

        var result = await env.Service.UpdateUserDetails("missing", UpdateVm());

        Assert.Equal(ServiceError.NotFound, result.Error);
    }
}