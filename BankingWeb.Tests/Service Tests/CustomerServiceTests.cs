using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Core.Services.Customers;
using BankingWeb.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;

namespace BankingWeb.Tests.Service_Tests;

public class CustomerServiceTests
{
    private static readonly IMapper Mapper = new MapperConfiguration(cfg => cfg.AddProfile<AutoMapperProfile>(), NullLoggerFactory.Instance).CreateMapper();

    private static Customer CurrentCustomer(string id = "1", string email = "tester@localhost.com") => new()
    {
        Id = id,
        Email = email,
        UserName = email,
        FirstName = "James",
        LastName = "Brown",
        DateOfBirth = new DateOnly(1950, 12, 11),
        Address1 = "Beagel street",
        Address2 = "",
        City = "London",
        Postcode = "SW1A 1AA"
    };

    private static UpdateDetailsVM UpdateVm() => new()
    {
        FirstName = "James",
        Email = "tester@localhost.com"
    };

    private static (CustomerServices service, Mock<IAccountsServices> accounts) Arrange(Customer? customer = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var db = new Mock<ApplicationDbContext>(options);
        var customers = customer is null ? new List<Customer>() : new List<Customer> { customer };
        db.Setup(c => c.Users).Returns(customers.BuildMockDbSet().Object);

        var accounts = new Mock<IAccountsServices>();
        var service = new CustomerServices(db.Object, Mapper, accounts.Object);
        return (service, accounts);
    }

    [Fact]
    public async Task GetCustomer_ReturnsCustomerDetails()
    {
        var (service, _) = Arrange(CurrentCustomer("2"));

        var result = await service.GetCustomer("2");

        Assert.NotNull(result);
        Assert.Equal("2", result.Id);
        Assert.Equal("James", result.FirstName);
        Assert.Equal("tester@localhost.com", result.Email);
        Assert.True(string.IsNullOrEmpty(result.ConfirmEmail));
    }

    [Fact]
    public async Task GetCustomer_ReturnsNull_ifNotFound()
    {
        var (service, _) = Arrange();
        var result = await service.GetCustomer("1");
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateCustomerDetails_DelegatesToAccountsServiceWithCustomerId()
    {
        var (service, accounts) = Arrange();
        var vm = UpdateVm();
        accounts.Setup(a => a.UpdateUserDetails("3", vm)).ReturnsAsync(ServiceResult.Success());

        var result = await service.UpdateCustomerDetails("3", vm);

        Assert.True(result.Succeeded);
        accounts.Verify(a => a.UpdateUserDetails("3", vm), Times.Once);
    }

    [Fact]
    public async Task UpdateCustomerDetails_PassesFailureThrough()
    {
        var (service, accounts) = Arrange();
        accounts.Setup(a => a.UpdateUserDetails(It.IsAny<string>(), It.IsAny<UpdateDetailsVM>()))
            .ReturnsAsync(ServiceResult.Fail(ServiceError.EmailTaken));

        var result = await service.UpdateCustomerDetails("1", UpdateVm());

        Assert.Equal(ServiceError.EmailTaken, result.Error);
    }
}
