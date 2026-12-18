using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using BankingWeb.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Microsoft.Extensions.DependencyInjection;
using BankingWeb.Tests.Integration_Tests.Helpers;
using System.Security.Claims;
using BankingWeb.Core.Services.Cards;

namespace BankingWeb.Tests.Service_Tests;

[Collection("Database")]
public class AccountServiceTests(BankingWebApplicationFactory factory):IAsyncLifetime
{
    private const string TesterUserName = "username";
    private readonly BankingWebApplicationFactory _factory = factory;
    private readonly IServiceScope _scope = factory.Services.CreateScope();

    private ApplicationDbContext Db => _scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync()
    {
        _scope.Dispose();
        return Task.CompletedTask;
    }

    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();


    private static SignInManager<Customer> RealSignInManager(IServiceProvider services, UserManager<Customer> userManager)
    {
        var authService = new Mock<IAuthenticationService>();
        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddSingleton(authService.Object).BuildServiceProvider()
        };
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(a => a.HttpContext).Returns(httpContext);
        
        authService.Setup(a => a.AuthenticateAsync(It.IsAny<HttpContext>(), It.IsAny<string>()))
            .ReturnsAsync(AuthenticateResult.Success(new AuthenticationTicket(
                new ClaimsPrincipal(new ClaimsIdentity()),
                new AuthenticationProperties(),
                IdentityConstants.ApplicationScheme)));

        return new SignInManager<Customer>(
            userManager,
            httpContextAccessor.Object,
            services.GetRequiredService<IUserClaimsPrincipalFactory<Customer>>(),
            services.GetRequiredService<IOptions<IdentityOptions>>(),
            NullLogger<SignInManager<Customer>>.Instance,
            services.GetRequiredService<IAuthenticationSchemeProvider>(),
            services.GetRequiredService<IUserConfirmation<Customer>>());
    }

    private static RegisterVM registerVM() => new()
    {
        FirstName = "Jenny",
        LastName = "Brown",
        Email = "tester@localhost1.com",
        Username = "tester@localhost1.com",
        DateOfBirth = new DateOnly(1950, 12, 11),
        Password = "P@ssword2",
        ConfirmPassword = "P@ssword2",
        City = "London",
        Address1 = "Beagel street",
        Postcode = "LND 23P"
    };

    private static ChangePasswordVM ChangePasswordVM( string old = "Password@123", string newPass = "NewPass@123", string confirm = "") => new()
    {
        OldPassword = old,
        NewPassword = newPass,
        ConfirmPassword = confirm == "" ? newPass : confirm
    };

    private static LoginVM LoginVm(string user = "tester@localhost.com", string password = "P@ssword1") => new()
    {
        Username = user,
        Password = password,
        RememberMe = true
    };

    private static UpdateDetailsVM NewDetailsVm(string email, string? confirmEmail = null, string address1 = "1 New Road", string address2 = "Flat 2") => new()
    {
        Email = email,
        ConfirmEmail = confirmEmail ?? email,
        FirstName = "Jim",
        LastName = "Green",
        City = "Leeds",
        Postcode = "LS1 4AP",
        Address1 = address1,
        Address2 = address2
    };

   private static SeedData.CardSeed NewCards(string accountNumber = "124515", string customerId = TesterUserName, decimal balance = 0M, int statusId = 1, bool isBlocked = false, decimal limit=100) =>
        new(accountNumber, customerId, balance, statusId, isBlocked, limit);

    private static CloseAccountVM CloseAccountVm(string password) => new() { Password = password };

    private static SeedData.CustomerSeed NewCustomer(string username = TesterUserName, string email = "tester@mail.com", string address2 = "") =>
        new(username, "Test", "User", email, email, "City", "AB1 2CD", new DateOnly(1990, 1, 1), "Password@123", "1 Street", address2);

    private AccountsServices NewService()
    {
        var userManager = _scope.ServiceProvider.GetRequiredService<UserManager<Customer>>();
        var signInManager = RealSignInManager(_scope.ServiceProvider, userManager);
        return new AccountsServices(userManager, signInManager, Db, Mapper);
    }

    private async Task ArrangeAsync(params SeedData.CustomerSeed[] customers) =>
        await new SeedData(_factory).CreateCustomerAsync(Db, customers);

    private async Task ArrangeCardAsync(params SeedData.CardSeed[] cards) =>
        await new SeedData(_factory).CreateAsync(Db, cards);
    private async Task<string> TesterIdAsync() => (await Db.Users.SingleAsync(u => u.UserName == TesterUserName)).Id;

    private async Task<Customer> SavedTesterAsync() => await Db.Users.SingleAsync(u => u.UserName == TesterUserName);


    [Fact]
    public async Task RegisterNewCustomerAndAccount_ReturnsSuccessWithValidModel()
    {
        var service = NewService();

        var result = await service.RegisterNewCustomerAndAccount(registerVM());
        Assert.NotNull(result);
        Assert.True(result.Succeeded);
    }


    [Fact]
    public async Task Login_ReturnsSuccessIfCustomerExists()
    {
        await ArrangeAsync(NewCustomer());
        var service = NewService();

        var result = await service.LoginUser(LoginVm("username", "Password@123"));
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Login_ReturnsFailIfWrongPassword()
    {
        await ArrangeAsync(NewCustomer());
        var service = NewService();

        var result = await service.LoginUser(LoginVm("username", "wrong"));
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdateUserDetails_SavesAllEditableFields()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().UpdateUserDetails(await TesterIdAsync(), NewDetailsVm("tester@mail3.com"));

        Assert.True(result.Succeeded);
        var saved = await SavedTesterAsync();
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
        await ArrangeAsync(NewCustomer());
        var result = await NewService().UpdateUserDetails(await TesterIdAsync(), NewDetailsVm("tester@mail.com"));

        Assert.True(result.Succeeded);
        var saved = await SavedTesterAsync();
        Assert.Equal("Jim", saved.FirstName);
        Assert.Equal("tester@mail.com", saved.Email);

    }

    [Fact]
    public async Task UpdateUserDetails_ChangesEmailWhenConfirmed()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().UpdateUserDetails(await TesterIdAsync(), NewDetailsVm("new@email.com"));

        Assert.True(result.Succeeded);
        var saved = await SavedTesterAsync();
        Assert.Equal("new@email.com", saved.Email);
        Assert.Equal("NEW@EMAIL.COM", saved.NormalizedEmail);
    }

    [Fact]
    public async Task UpdateUserDetails_FailsIfChangedEmailNotConfirmed()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().UpdateUserDetails(await TesterIdAsync(), NewDetailsVm("new@email.com", "other@email.com"));

        Assert.Equal(ServiceError.EmailMismatch, result.Error);
        var saved = await SavedTesterAsync();
        Assert.Equal("tester@mail.com", saved.Email);
        Assert.Equal("Test", saved.FirstName);
    }

    [Fact]
    public async Task UpdateUserDetails_FailsDuplicateEmail()
    {
        await ArrangeAsync(NewCustomer(), NewCustomer("other", "taken@localhost.com"));
        var result = await NewService().UpdateUserDetails(await TesterIdAsync(), NewDetailsVm("taken@localhost.com"));

        Assert.Equal(ServiceError.EmailTaken, result.Error);
        var saved = await SavedTesterAsync();
        Assert.Equal("tester@mail.com", saved.Email);
    }

    [Fact]
    public async Task UpdateUserDetails_CanClearAddress2()
    {
        await ArrangeAsync(NewCustomer(address2: "Flat 2"));
        var result = await NewService().UpdateUserDetails(await TesterIdAsync(),
            NewDetailsVm("tester@mail.com", address1: "", address2: ""));

        Assert.True(result.Succeeded);
        var saved = await SavedTesterAsync();
        Assert.True(string.IsNullOrEmpty(saved.Address2));
    }

    [Fact]
    public async Task UpdateUserDetails_DoesNotChangeUserNameOrDateOfBirth()
    {
        await ArrangeAsync(NewCustomer());
        await NewService().UpdateUserDetails(await TesterIdAsync(),
            NewDetailsVm("tester@mail.com", address1: "", address2: ""));

        var saved = await SavedTesterAsync();
        Assert.Equal("username", saved.UserName);
        Assert.Equal(new DateOnly(1990,1,1), saved.DateOfBirth);
    }

    [Fact]
    public async Task UpdateUserDetails_ReturnsNotFoundForUnknownId()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().UpdateUserDetails("wrong-id",
            NewDetailsVm("tester@mail.com", address1: "", address2: ""));
        Assert.Equal(ServiceError.NotFound, result.Error);
    }

    [Fact]
    public async Task UpdatePassword_FailsIfCurrentPasswordWrong()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().ChangePassword(
            ChangePasswordVM(old: "wrong"),await TesterIdAsync());
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task UpdatePassword_ChangesStoredPassword()
    {
        await ArrangeAsync(NewCustomer());
        var oldHash = (await SavedTesterAsync()).PasswordHash;

        var result = await NewService().ChangePassword(
            ChangePasswordVM(old: "Password@123", newPass: "NewPass@123"),await TesterIdAsync());

        Assert.True(result.Succeeded);
        var saved = await Db.Users.AsNoTracking().SingleAsync(u => u.UserName == TesterUserName);
        Assert.NotEqual(oldHash, saved.PasswordHash);
    }

    [Fact]
    public async Task ChangePassword_FailsForUnknownCustomer()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().ChangePassword(
            ChangePasswordVM(old: "Password@123", newPass: "NewPass@123"),"not-id");
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CloseAccount_FailsIfPasswordWrong()
    {
        await ArrangeAsync(NewCustomer());
        var result = await NewService().CloseAccount(await TesterIdAsync(), CloseAccountVm("wrong"));
        Assert.Equal(ServiceError.WrongPassword, result.Error);
    }

    [Fact]
    public async Task CloseAccount_SucceedsWithCorrectPassword()
    {
        await ArrangeCardAsync(NewCards());
        var result = await NewService().CloseAccount(await TesterIdAsync(), CloseAccountVm("Password@123"));
        Assert.True(result.Succeeded);
        
        var customerId = await TesterIdAsync();
        var account = await Db.Accounts.AsNoTracking().Include(a => a.Cards).SingleAsync(a => a.UserId == customerId);
        Assert.Equal((int)CardStatusEnum.Inactive, account.StatusTypeId);
        Assert.All(account.Cards!, c => Assert.Equal((int)CardStatusEnum.Inactive, c.StatusTypeId));
    }

    [Fact]
    public async Task CloseAccount_IgnoresBalanceOnAlreadyClosedCard()
    {
        await ArrangeCardAsync(NewCards(balance: 100M, statusId: (int)CardStatusEnum.Inactive));
        var result = await NewService().CloseAccount(await TesterIdAsync(), CloseAccountVm("Password@123"));
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task CloseAccount_FailsIfCardHasBalance()
    {
        await ArrangeCardAsync(NewCards(balance: 100M));
        var result = await NewService().CloseAccount(await TesterIdAsync(), CloseAccountVm("Password@123"));
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CloseAccount_FailsIfOneCardHasBalanceAndOneIsZero()
    {
        await ArrangeCardAsync([NewCards(balance: 100M), NewCards(accountNumber: "123665")]);
        var result = await NewService().CloseAccount(await TesterIdAsync(), CloseAccountVm("Password@123"));
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CloseAccount_ClosedAccountCannotLogin()
    {
        await ArrangeCardAsync(NewCards());
        var customerId = await TesterIdAsync();
        await NewService().CloseAccount(customerId, CloseAccountVm("Password@123"));
        var result = await NewService().LoginUser(LoginVm(TesterUserName, "Password@123"));
        Assert.Equal(SignInResult.NotAllowed, result);
    }
    
    [Fact]
    public async Task CloseAccount_FailsIfBlockedCardHasBalance()
    {
        await ArrangeCardAsync(NewCards(isBlocked: true, balance: 100M));
        var result = await NewService().CloseAccount(await TesterIdAsync(), CloseAccountVm("Password@123"));
        Assert.False(result.Succeeded);
    }
}