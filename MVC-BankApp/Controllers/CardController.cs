using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MVC_BankApp.Controllers;

[Authorize]
public class CardController:Controller
{
    private readonly Random _random = new();
    private const string Nii = "400000";
    
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
    
    [HttpPost]
    public IActionResult Create()
    {
        var cardNumber = CreateCardNumber();
        var cardDetails = new
        {
            maskedCardNumber = cardNumber,
            balance = 300.00,
            status = "open"
        };
        return View(cardDetails);
    }
    
    [HttpGet]
    public IActionResult Details()
    {
        var cardNumber = CreateCardNumber();
        
        return View(cardNumber);
    }
    
    [HttpPost]
    public IActionResult ChangePin(String oldPin, String newPin)
    {
        var combinedPin = oldPin + newPin;
        return View(combinedPin);
    }
    
    [HttpGet]
    public IActionResult ChangePin()
    {
        return View();
    }
    
    [HttpPost]
    public IActionResult Close()
    {
        return View();
    }
    
    private string CreateCardNumber()
    {
        var randomAccountNum = _random.Next(100000000, 999999999);
        var accountNum = randomAccountNum.ToString();
        var unfinishedAccount = Nii + accountNum;
        var lastDigit = LuhnCard(unfinishedAccount);
        var cardNum = unfinishedAccount + lastDigit;
        return cardNum;
    }
    
    private string LuhnCard(string cardNum)
    {
        var sum = 0;
        var cardNumLength = cardNum.Length;
        for(var i = 0; i < cardNum.Length; i++)
        {
            var character = cardNum[i];
            var x = (int)Char.GetNumericValue(character);
            var positionFromRight = cardNumLength - i;
            if (positionFromRight % 2 != 0)
            {
                x *=  2;
                if (x>9)
                {
                    x -= 9;
                }
            }
            sum += x;
        }
        var checkSum = (10-(sum % 10)) % 10;
        return checkSum.ToString();
    }
    
}