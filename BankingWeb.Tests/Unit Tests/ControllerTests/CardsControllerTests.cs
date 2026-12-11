using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using BankingWeb.Core.Models.Card;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Web.Controllers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace BankingWeb.Tests.Unit_Tests.ControllerTests;

public class CardsControllerTests
{

    private readonly Mock<ICardsService> _mockCardsService;

    public CardsControllerTests()
    {
        _mockCardsService = new Mock<ICardsService>();
    }
    [Fact]
    public async Task Index_ReturnsViewWithAllUsersCards()
    {
        _mockCardsService.Setup(s => s.GetAllCardsByCustomerId("something")).Returns(Task.FromResult<IEnumerable<CardDetailsVM>>(new List<CardDetailsVM>
        {
            new() { Id = "1", AccountNumber = "12345678", CardNumber = "1234333", CardBalance = "7.45", CardStatus = "Active" },
            new() { Id = "2", AccountNumber = "87654321", CardNumber = "4321123", CardBalance = "15.00", CardStatus = "Inactive" }
        }));
        var controller = CreateCardsController();

        var result = await controller.Index();

        var model = Assert.IsAssignableFrom<IEnumerable<CardDetailsVM>>((result as ViewResult)?.Model);
        Assert.Equal(2, model.Count());
    }

    [Fact]
    public async Task Index_ReturnsViewWithNoCards()
    {
        
        _mockCardsService.Setup(s => s.GetAllCardsByCustomerId("something")).Returns(Task.FromResult<IEnumerable<CardDetailsVM>>([]));
        var controller = CreateCardsController();

        var result = await controller.Index();

        var model = Assert.IsAssignableFrom<IEnumerable<CardDetailsVM>>((result as ViewResult)?.Model);
        Assert.Empty(model);
    }

    [Fact]
    public async Task Create_RedirectsToCardConfirmation()
    {
        _mockCardsService.Setup(s => s.CreateCard("something")).Returns(Task.FromResult(
            new CreateCardVM() { Id = 1, AccountNumber = "12345678", CardNumber = "1234333", PinNumber = "1233"}
        ));
        var controller = CreateCardsController();

        var result = await controller.Create() as RedirectToActionResult;
        
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("CardConfirmation", result.ActionName);
    }


    [Fact]
    public async Task Details_ReturnsViewWithCardDetails()
    {
        _mockCardsService.Setup(s => s.GetCardByCustomerAndCardId("something", 1)).Returns(Task.FromResult<CardDetailsVM?>(
            new CardDetailsVM
            {
                Id = "1",
                AccountNumber = "12345678",
                CardNumber = "1234333",
                CardBalance = "7.45",
                CardStatus = "Active"

            }));
        var controller = new CardsController(_mockCardsService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
                    {
                        new(ClaimTypes.NameIdentifier, "something")
                    }, "mock"))
                }
            }
        };

        var result = await controller.Details(1);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Details_ReturnsNotFoundForInvalidCardId()
    {
        _mockCardsService.Setup(s => s.GetCardByCustomerAndCardId("something", 999)).Returns(Task.FromResult<CardDetailsVM?>(null));
        var controller = CreateCardsController();

        var result = await controller.Details(999);

        Assert.IsType<NotFoundResult>(result);
    }


    [Fact]
    public async Task ChangePin_ReturnsViewWithPin()
    {
        _mockCardsService.Setup(s => s.GetCardByCustomerAndCardId("something", 1)).Returns(Task.FromResult<CardDetailsVM?>(new CardDetailsVM() { Id = "1" }));
        var controller = CreateCardsController();

        var result = await controller.ChangePin(1);

        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task ChangePin_RedirectsToDetailsOnSuccess()
    {
        var changePinModel = new ChangePinVM() { Id = 1, OldPin = "1234", NewPin = "5678", ConfirmNewPin = "5678" };

        _mockCardsService.Setup(s => s.UpdatePin("something", 1, changePinModel)).Returns(Task.FromResult(true));

        var controller = CreateCardsController();

        var result = await controller.ChangePin(changePinModel) as RedirectToActionResult;
        
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", result.ActionName);

    }

    [Fact]
    public async Task ChangePin_AddsModelErrorWhenCardNotFound(){
        _mockCardsService.Setup(s => s.UpdatePin("something", 23, It.IsAny<ChangePinVM>()))
               .Throws(new InvalidOperationException("duplicate"));

        var changePinModel = new ChangePinVM() { Id = 23, OldPin = "1234", NewPin = "5678", ConfirmNewPin = "5678" };

        var controller = CreateCardsController();

        await controller.ChangePin(changePinModel);

        Assert.False(controller.ModelState.IsValid);
    }

    [Fact]
    public async Task ChangePin_ReturnsInvalidExceptionForMismatchedPins()
    {
        var changePinModel = new ChangePinVM() { Id = 1, OldPin = "1234", NewPin = "5678", ConfirmNewPin = "0000" };

        _mockCardsService.Setup(s => s.UpdatePin("something", 1, It.IsAny<ChangePinVM>()))
               .Throws(new InvalidOperationException("Mismatched pins"));
        

        var controller = CreateCardsController();

        await controller.ChangePin(changePinModel);

        Assert.False(controller.ModelState.IsValid);
    }


    [Fact]     
    public async Task CardConfirmation_ReturnsViewWithCardDetails()
    {
        _mockCardsService.Setup(s => s.GetCardByCustomerAndCardId("something", 1)).Returns(Task.FromResult<CardDetailsVM?>(new CardDetailsVM() { Id = "1" }));

        var controller = CreateCardsController();

        var result = await controller.CardConfirmation(1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<CardDetailsVM>(viewResult.Model);
        Assert.Equal("1", model.Id);
    }


    [Fact]
    public async Task CardConfirmation_ReturnsNotFoundForInvalidCardId()
    {
        _mockCardsService.Setup(s => s.GetCardByCustomerAndCardId("something", 999)).Returns(Task.FromResult<CardDetailsVM?>(null));

        var controller = CreateCardsController();

        var result = await controller.CardConfirmation(999);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Close_RedirectsToViewWhenSuccessful()
    {
        _mockCardsService.Setup(s => s.DeleteCard("something", 1)).Returns(Task.FromResult(true));

        var controller = CreateCardsController();
        

        var result = await controller.Close(1) as RedirectToActionResult;

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Index", redirectResult.ActionName);
    }

    [Fact]
    public async Task Close_ReturnsInvalidExceptionForUnsuccessfulClose()
    {
        _mockCardsService.Setup(s => s.DeleteCard("something", 1)).Throws(new InvalidOperationException());

        var controller = CreateCardsController();
        
        var result = await controller.Close(1);

        var redirectResult = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal("Details", redirectResult.ActionName);
    }

    private CardsController CreateCardsController()
    {
        var httpContext = new DefaultHttpContext()
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new(ClaimTypes.NameIdentifier, "something")
            ], "mock"))
        };

        return new CardsController(_mockCardsService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            },
            TempData = new TempDataDictionary(httpContext, Mock.Of<ITempDataProvider>())
        };
    }
}