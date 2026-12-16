using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Core.Services.Customers;
using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

[Collection("Database")]
public class CustomerServiceTests(BankingWebApplicationFactory factory):IAsyncLifetime
{
    private readonly BankingWebApplicationFactory _factory = factory;
    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private async Task<Customer> SeededCustomerAsync(ApplicationDbContext context, string username = "user", string email = "test@mail.com", string city = "City")
    {
   
        await new SeedData(_factory).CreateCustomerAsync(context,
            new SeedData.CustomerSeed(username, "Test", "User", email, email, city, "AB1 2CD", new DateOnly(1990,1,1), "Password","1 Street")
        );

        var customer = await context.Users.SingleAsync(c => c.UserName == username);
    
        return customer;
    }

    [Fact]
    public async Task GetCustomer_ReturnsCustomerDetails()
    {
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var service = new CustomerServices(context, Mapper, new Mock<IAccountsServices>().Object);
        var customer = await SeededCustomerAsync(context);

        var result = await service.GetCustomer(customer.Id);

        Assert.NotNull(result);
        Assert.Equal("Test", result.FirstName);
        Assert.Equal("User", result.LastName);
        Assert.True(string.IsNullOrEmpty(result.ConfirmEmail));
    }

    [Fact]
    public async Task GetCustomer_ReturnsNull_ifNotFound()
    {

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        await SeededCustomerAsync(context);

        var service = new CustomerServices(context, Mapper, new Mock<IAccountsServices>().Object);

        var result = await service.GetCustomer("nonexistent");
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateCustomerDetails_DelegatesToAccountsServiceWithCustomerId()
    {

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        

        var customer = await SeededCustomerAsync(context);
        var accounts = new Mock<IAccountsServices>();
        accounts.Setup(a => a.UpdateUserDetails(customer.Id, It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Success());

        var service = new CustomerServices(context, Mapper, accounts.Object);

        var result = await service.UpdateCustomerDetails(customer.Id, new UpdateDetailsVM());

        Assert.True(result.Succeeded);
        accounts.Verify(a => a.UpdateUserDetails(customer.Id, It.IsAny<UpdateDetailsVM>()), Times.Once);
    }

    [Fact]
    public async Task UpdateCustomerDetails_PassesFailureThrough()
    {

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        
        var customer = await SeededCustomerAsync(context);
        var accounts = new Mock<IAccountsServices>();
        accounts.Setup(a => a.UpdateUserDetails(customer.Id, It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Fail(ServiceError.EmailTaken));

        var service = new CustomerServices(context, Mapper, accounts.Object);

        var result = await service.UpdateCustomerDetails(customer.Id, new UpdateDetailsVM());

        Assert.Equal(ServiceError.EmailTaken, result.Error);
    }
}
