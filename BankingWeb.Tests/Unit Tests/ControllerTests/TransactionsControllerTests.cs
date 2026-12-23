using System.Security.Claims;
using BankingWeb.Core.Models;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Transactions;
using BankingWeb.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace BankingWeb.Tests.Unit_Tests.ControllerTests;

public class TransactionsControllerTests
{
    private readonly Mock<ITransactionsService> _mockTransactionsService;

    public TransactionsControllerTests()
    {
        _mockTransactionsService = new Mock<ITransactionsService>();
    }

    [Fact]
    public async Task Deposit_RedirectsToDetailsOnSuccess()
    {
        var depositModel = new AmountVM() { Id = 1, Amount = 100 };

        _mockTransactionsService.Setup(s => s.Deposit("something", It.IsAny<AmountVM>()))
               .ReturnsAsync(ServiceResult.Success());

        var controller = CreateTransactionsController();

        var result = await controller.Deposit(depositModel) as RedirectToActionResult;

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", result.ActionName);
    }

    [Fact]
    public async Task Deposit_AddsModelErrorWhenDepositFails()
    {
        var depositModel = new AmountVM() { Id = 1, Amount = 100 };

        _mockTransactionsService.Setup(s => s.Deposit("something", It.IsAny<AmountVM>()))
               .ReturnsAsync(ServiceResult.Fail(ServiceError.CardInactive));
        var controller = CreateTransactionsController();

        await controller.Deposit(depositModel);

        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task Deposit_ReturnsViewWhenModelStateIsInvalid()
    {
        var depositModel = new AmountVM() { Id = 1, Amount = 100 };

        var controller = CreateTransactionsController();
        controller.ModelState.AddModelError("Amount", "Required");

        var result = await controller.Deposit(depositModel);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public void Deposit_ReturnsView()
    {
        var mockId = 1;

        var controller = new TransactionsController(_mockTransactionsService.Object);

        var result = controller.Deposit(mockId) as ViewResult;

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public void Withdraw_ReturnsView()
    {
        var mockId = 1;

        var controller = new TransactionsController(_mockTransactionsService.Object);

        var result = controller.Withdraw(mockId) as ViewResult;

        Assert.IsType<ViewResult>(result);
    }


    [Fact]
    public async Task Withdraw_RedirectsToActionWhenSuccessful()
    {
        var withdrawModel = new AmountVM() { Id = 1, Amount = 100 };

        _mockTransactionsService.Setup(s => s.Withdraw("something", It.IsAny<AmountVM>()))
               .ReturnsAsync(ServiceResult.Success());

        var controller = CreateTransactionsController();

        var result = await controller.Withdraw(withdrawModel);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Cards", redirectResult.ControllerName = "Cards");
    }

    [Fact]
    public async Task Withdraw_ReturnsViewWhenModelStateIsInvalid()
    {
        var withdrawModel = new AmountVM() { Id = 1, Amount = 100 };

        var controller = CreateTransactionsController();
        controller.ModelState.AddModelError("Amount", "Required");

        var result = await controller.Withdraw(withdrawModel);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public void Transfer_ReturnsView()
    {
        var mockId = 1;

        var controller = new TransactionsController(_mockTransactionsService.Object);

        var result = controller.Transfer(mockId) as ViewResult;

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Transfer_RedirectsToActionWhenSuccessful()
    {
        var transferModel = new TransferVM() { Id = 1, Amount = 100, RecipientAccount = "43234543" };

        _mockTransactionsService.Setup(s => s.Transfer("something", It.IsAny<TransferVM>()))
               .ReturnsAsync(ServiceResult.Success());

        var controller = CreateTransactionsController();

        var result = await controller.Transfer(transferModel);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Cards", redirectResult.ControllerName = "Cards");
    }

    [Fact]
    public async Task Transfer_ReturnsViewWhenModelStateIsInvalid()
    {
        var transferModel = new TransferVM() { Id = 1, Amount = -100, RecipientAccount = "43234543" };

        var controller = CreateTransactionsController();
        controller.ModelState.AddModelError("Amount", "Needs to be positive and non-zero");

        var result = await controller.Transfer(transferModel);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Transfer_AddsModelErrorWhenServiceFails()
    {
        var transferModel = new TransferVM() { Id = 1, Amount = 100, RecipientAccount = "43234543" };

        _mockTransactionsService.Setup(s => s.Transfer("something", It.IsAny<TransferVM>()))
               .ReturnsAsync(ServiceResult.Fail(ServiceError.InsufficientFunds));

        var controller = CreateTransactionsController();

        await controller.Transfer(transferModel);
        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task History_ReturnsViewWithTransactions()
    {
        _mockTransactionsService.Setup(s => s.GetTransactions(1,1, "something", null, null,null))
               .ReturnsAsync( new PaginatedList<TransactionsVM>(
                  [new() { Date = DateTime.Now, Amount = 100, Type = "Deposit", Description = "Initial deposit", BalanceAfter = 100M }],
                  1,
                  1
               ));
        
        var controller = CreateTransactionsController();

        var result = await controller.History(1,1, null, null, null);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TransactionsSearchVM>(view.Model);
        Assert.Single(model.Transactions!.Items);
    }

    [Fact]
    public async Task History_ReturnsNotFoundForAnotherCustomersCard()
    {
        _mockTransactionsService.Setup(s => s.GetTransactions(1, 1, "something", null, null, null, "", 10))
            .ReturnsAsync((PaginatedList<TransactionsVM>?)null);
        var controller = CreateTransactionsController();

        var result = await controller.History(1);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task History_FromAfterTo_ReturnsViewWithErrorAndSkipsService()
    {
        var controller = CreateTransactionsController();

        var result = await controller.History(1, from: DateTime.Today, to: DateTime.Today.AddDays(-1));

        var view = Assert.IsType<ViewResult>(result);
        Assert.IsType<TransactionsSearchVM>(view.Model);
        Assert.False(controller.ModelState.IsValid);
        _mockTransactionsService.Verify(s => s.GetTransactions(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string>(),
            It.IsAny<TransactionTypeEnum?>(), It.IsAny<DateTime?>(), It.IsAny<DateTime?>(), It.IsAny<string>(), It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    [InlineData("  rent  ", "rent")]
    public async Task History_NormalisesSearch(string? input, string expected)
    {
        _mockTransactionsService.Setup(s => s.GetTransactions(1, 1, "something", null, null, null, expected, 10))
            .ReturnsAsync(new PaginatedList<TransactionsVM>([], 1, 0));
        var controller = CreateTransactionsController();

        var result = await controller.History(1, search: input!);

        Assert.IsType<ViewResult>(result);
        _mockTransactionsService.Verify(s => s.GetTransactions(1, 1, "something", null, null, null, expected, 10), Times.Once);
    }

    [Fact]
    public async Task History_TruncatesSearchTo100Characters()
    {
        _mockTransactionsService.Setup(s => s.GetTransactions(1, 1, "something", null, null, null, It.IsAny<string>(), 10))
            .ReturnsAsync(new PaginatedList<TransactionsVM>([], 1, 0));
        var controller = CreateTransactionsController();

        await controller.History(1, search: new string('a', 150));

        _mockTransactionsService.Verify(s => s.GetTransactions(1, 1, "something", null, null, null,
            It.Is<string>(t => t.Length == 100), 10), Times.Once);
    }

    private DefaultHttpContext CreateHttpContext()
    {
        var httpContext = new DefaultHttpContext()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, "something")
            ], "mock"))
        };
        return httpContext;
    }

    private TransactionsController CreateTransactionsController()
    {
        var httpContext = CreateHttpContext();
        var controller = new TransactionsController(_mockTransactionsService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext,
            },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
        return controller;
    }

}