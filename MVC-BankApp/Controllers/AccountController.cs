using Microsoft.AspNetCore.Identity;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Account;
using MVC_BankApp.Services.Accounts;

namespace MVC_BankApp.Controllers;
using Microsoft.AspNetCore.Mvc;
using MVC_BankApp.Services.Cards;

public class AccountController(IAccountsServices accountsServices):Controller
{
    
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVM model,  string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (ModelState.IsValid)
        {
            var result = await accountsServices.LoginUser(model);
            if (result.Succeeded)
            {
                if (Url.IsLocalUrl(returnUrl))
                    return LocalRedirect(returnUrl!);
                return RedirectToAction("Index", "Cards");
            }
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Too many failed attempts. Your account is locked for 5 minutes.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
            }
            
        }
        
        return View(model);
    }
    
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVM model)
    {
        if (ModelState.IsValid)
        {
            var result = await accountsServices.RegisterNewCustomerAndAccount(model);
            if (result?.Succeeded ?? false)
            {
                return RedirectToAction("Index", "Cards");
            }
            else
            {
                foreach (var error in result?.Errors ?? [])
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
        }
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken] 
    public async Task<IActionResult>  Logout()
    {
        await accountsServices.LogoutUser();
        return RedirectToAction("Index", "Home");
    }
}