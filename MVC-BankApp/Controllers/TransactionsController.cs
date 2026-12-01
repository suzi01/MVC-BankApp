using Microsoft.AspNetCore.Mvc;

namespace MVC_BankApp.Controllers;

public class TransactionsController:Controller
{
    public IActionResult Deposit()
    {
        return View();
    }
    
    public IActionResult Withdraw()
    {
        return View();
    }
    
    public IActionResult Transfer()
    {
        return View();
    }
    
    public IActionResult History()
    {
        return View();
    }
}
