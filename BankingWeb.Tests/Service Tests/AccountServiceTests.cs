using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MockQueryable.Moq;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

public class AccountServiceTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();
    private static Mock<UserManager<Customer>> UserManager = new Mock<UserManager<Customer>>(Mock.Of<IUserStore<Customer>>(), null, null, null, null, null, null, null, null);
    private static Mock<SignInManager<Customer>> SignInManager(UserManager<Customer> u) => new(
        u,
        Mock.Of<IHttpContextAccessor>(),
        Mock.Of<IUserClaimsPrincipalFactory<Customer>>(),
        Options.Create(new IdentityOptions()),
        NullLogger<SignInManager<Customer>>.Instance,
        Mock.Of<IAuthenticationSchemeProvider>(),
        Mock.Of<IUserConfirmation<Customer>>());

    private static Customer NewCustomer(string id = "1", string email = "tester@localhost.com") => new() 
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
        Address2 = "",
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
        var userManager = UserManager;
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
}