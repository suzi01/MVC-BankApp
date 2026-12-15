using AutoMapper;
using BankingWeb.Core.MappingProfiles;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services;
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
        NormalizedEmail = email.ToUpper(),
        NormalizedUserName = email.ToUpper(),
        UserName = email,
        // IdentityUser generates these with Guid.NewGuid() in its constructor, so they must be fixed here or the seed changes on every build.
        ConcurrencyStamp = "75516df1-0e90-4922-955c-83134e02f884",
        SecurityStamp = "b4722161-8dcc-4541-a573-0639fd292ec4",
        // Precomputed Identity hash for "P@ssword1". Hashing at build time changes the seed on every build.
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

    private static UpdateDetailsVM UpdateVm() => new()
    {
        FirstName = "James"
    };

    private static (CustomerServices service, Mock<ApplicationDbContext> db) Arrange(
        Customer? customer = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().Options;
        var db = new Mock<ApplicationDbContext>(options);
        var customers = customer is null ? new List<Customer>() : new List<Customer> { customer };
        db.Setup(c => c.Users).Returns(customers.BuildMockDbSet().Object);

        var service = new CustomerServices(db.Object, Mapper);
        return (service, db);
    }

    [Fact]
    public async Task GetTransactions_ReturnCustomerDetails()
    {
        var (service, _) = Arrange(CurrentCustomer("2"));

        var result = await service.GetCustomer("2");
        Assert.NotNull(result);
        Assert.Equal("2", result.Id);
    }

    [Fact]
    public async Task GetCustomer_ReturnsNull_ifNotFound()
    {
        var (service, _) = Arrange();
        var result = await service.GetCustomer("1");
        Assert.Null(result);
    }

    [Fact]
    public async Task UpdateCustomer_ReturnsSuccess_IfExists()
    {
        var (service, _) = Arrange(CurrentCustomer("3"));
        var result = await service.UpdateCustomerDetails("3", UpdateVm());
        Assert.NotNull(result);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task UpdateCustomer_ReturnsNotFound_IfCustomerMissing()
    {
        var (service, _) = Arrange();
        var result = await service.UpdateCustomerDetails("1", UpdateVm());
        Assert.Equal(ServiceError.NotFound, result.Error);
    }
}