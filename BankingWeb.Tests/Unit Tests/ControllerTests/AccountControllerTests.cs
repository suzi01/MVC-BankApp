using System.Security.Claims;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace BankingWeb.Tests.Unit_Tests.ControllerTests;

public class AccountControllerTests
{
    private readonly Mock<IAccountsServices> _mockAccountsServices;

    public AccountControllerTests()
    {
        _mockAccountsServices = new Mock<IAccountsServices>();
    }
    
    [Fact]
    public async Task Login_RedirectsOnSuccessfulLogin()
    {
        _mockAccountsServices.Setup(s => s.LoginUser(It.IsAny<LoginVM>()))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);

        var controller = CreateAccountController();

        var result = await controller.Login(new LoginVM());
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public void Login_ReturnsLoginView()
    {
        var controller = CreateAccountController();

        var result = controller.Login();
        Assert.IsType<ViewResult>(result);

    }

    [Fact]
    public async Task Login_ReturnsViewOnModelFail()
    {
        _mockAccountsServices.Setup(s => s.LoginUser(It.IsAny<LoginVM>()))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);

        var controller = CreateAccountController();

        var result = await controller.Login(new LoginVM(){});
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public void Register_ReturnsLoginView()
    {
        var controller = CreateAccountController();

        var result = controller.Register();
        Assert.IsType<ViewResult>(result);

    }

    [Fact]
    public async Task Register_RedirectsOnSuccess()
    {
        _mockAccountsServices.Setup(s => s.RegisterNewCustomerAndAccount(It.IsAny<RegisterVM>()))
            .ReturnsAsync(IdentityResult.Success);
        var controller = CreateAccountController();

        var result = await controller.Register(new RegisterVM(){});
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task Register_ReturnsViewOnModelFail()
    {
        _mockAccountsServices.Setup(s => s.RegisterNewCustomerAndAccount(It.IsAny<RegisterVM>()))
            .ReturnsAsync(IdentityResult.Failed());
        var controller = CreateAccountController();

        var result = await controller.Register(new RegisterVM(){});
        Assert.IsType<ViewResult>(result);
    }


    private AccountController CreateAccountController()
    {
        var httpContext = new DefaultHttpContext()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new(ClaimTypes.NameIdentifier, "something")
            ], "mock"))
        };

        return new AccountController(_mockAccountsServices.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>()),
            // IsLocalUrl returns false on the loose mock, so a successful login takes the RedirectToAction path.
            Url = Mock.Of<IUrlHelper>()
        };
    }


}