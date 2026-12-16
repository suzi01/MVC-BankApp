using Moq;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services;
using Microsoft.AspNetCore.Mvc;
using BankingWeb.Core.Services.Customers;
using BankingWeb.Data;
using BankingWeb.Web.Controllers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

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
        _mockCustomerServices.Setup(s => s.GetCustomer("something")).Returns(Task.FromResult<UpdateDetailsVM?>(new UpdateDetailsVM()));
        var controller = CreateCustomerController();

        var result = await controller.CustomerDetails();
        Assert.IsType<ViewResult>(result);

    }

    [Fact]
    public async Task UpdateDetails_RedirectsOnSuccess()
    {
        _mockCustomerServices.Setup(s => s.UpdateCustomerDetails("something", It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Success());
        var controller = CreateCustomerController();

        var result = await controller.UpdateDetails(new UpdateDetailsVM{FirstName = "test"});
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("CustomerDetails", redirect.ActionName);
        Assert.NotNull(controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task UpdateDetails_EmailTaken_AddsErrorToEmailField()
    {
        _mockCustomerServices.Setup(s => s.UpdateCustomerDetails("something", It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Fail(ServiceError.EmailTaken));
        var controller = CreateCustomerController();

        var result = await controller.UpdateDetails(new UpdateDetailsVM());

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("CustomerDetails", view.ViewName);
        Assert.Equal("That email is already in use.", controller.ModelState[nameof(UpdateDetailsVM.Email)]!.Errors.Single().ErrorMessage);
    }

    [Fact]
    public async Task UpdateDetails_EmailMismatch_AddsErrorToConfirmEmailField()
    {
        _mockCustomerServices.Setup(s => s.UpdateCustomerDetails("something", It.IsAny<UpdateDetailsVM>())).ReturnsAsync(ServiceResult.Fail(ServiceError.EmailMismatch));
        var controller = CreateCustomerController();

        var result = await controller.UpdateDetails(new UpdateDetailsVM());

        Assert.IsType<ViewResult>(result);
        Assert.True(controller.ModelState.ContainsKey(nameof(UpdateDetailsVM.ConfirmEmail)));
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
            },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }
}