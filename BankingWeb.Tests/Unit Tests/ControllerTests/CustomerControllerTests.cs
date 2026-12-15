using Moq;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services;
using Microsoft.AspNetCore.Mvc;
using BankingWeb.Core.Services.Customers;
using BankingWeb.Data;
using BankingWeb.Web.Controllers;

namespace BankingWeb.Tests.Unit_Tests.ControllerTests;

public class CustomerControllerTests
{
    private readonly Mock<ICustomerServices> _mockCustomerServices;

    public CustomerControllerTests()
    {
        _mockCustomerServices = new Mock<ICustomerServices>();
    }

    [Fact]
    public async Task GetCustomer_ReturnsLoginViewWithUserDetails()
    {
        _mockCustomerServices.Setup(s => s.GetCustomer("something")).Returns(Task.FromResult<CustomerDetailsVM?>(new CustomerDetailsVM()));
        var controller = CreateCustomerController();

        var result = await controller.CustomerDetails("something");
        Assert.IsType<ViewResult>(result);

    }

    [Fact]
    public async Task UpdateDetails_RedirectsOnSuccess()
    {
        _mockCustomerServices.Setup(s => s.UpdateCustomerDetails("something", It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Success());
        var controller = CreateCustomerController();

        var result = await controller.UpdateDetails(new UpdateDetailsVM{FirstName = "test"});
        var viewResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("CustomerDetails", viewResult.ActionName);
    }

    [Fact]
    public async Task UpdateDetails_ReturnsNotFoundIfCustomerMissing()
    {
        _mockCustomerServices.Setup(s => s.UpdateCustomerDetails("something", It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Fail(ServiceError.NotFound));
        var controller = CreateCustomerController();

        var result = await controller.UpdateDetails(new UpdateDetailsVM{FirstName = "test", LastName = "test"});
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateDetails_ReturnsViewOnInvalidModel()
    {
        _mockCustomerServices.Setup(s => s.UpdateCustomerDetails("something", It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Fail(ServiceError.NotFound));
        var controller = CreateCustomerController();

        controller.ModelState.AddModelError("FirstName", "Required");

        var result = await controller.UpdateDetails(new UpdateDetailsVM());
        Assert.IsType<ViewResult>(result);
    }

    private CustomerController CreateCustomerController()
    {
        var httpContext = new DefaultHttpContext()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new(ClaimTypes.NameIdentifier, "something")
            ], "mock"))
        };

        return new CustomerController(_mockCustomerServices.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            }
        };
    }
}