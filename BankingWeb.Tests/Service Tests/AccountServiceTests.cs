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
}