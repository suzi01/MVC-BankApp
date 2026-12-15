using System.Security.Claims;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Services.Accounts;
using Microsoft.AspNetCore.Mvc;



namespace BankingWeb.Web.Controllers;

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

    [HttpGet]
    public async Task<IActionResult> ChangePassword()
    {
        return View(new ChangePasswordVM());
    }


    [HttpPost]
    public async Task<IActionResult> ChangePassword(ChangePasswordVM model)
    {
        if(!ModelState.IsValid)
        {
            return View(model);
        }
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId))
        {
            return Challenge();
        }

        var result = await accountsServices.ChangePassword(model, customerId);
        if(!result.Succeeded)
        {
            ModelState.AddModelError("", "Error changing password");
            return View(model);
        }
        return RedirectToAction("PasswordChangedSuccess");
    }

    [HttpPost]
    public async Task<IActionResult> CloseAccount()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(customerId)) 
        {
            return Challenge();
        }
        var result = await accountsServices.CloseAccount(customerId);
        if(!result.Succeeded)
        {
            ModelState.AddModelError("", "Error closing account");
        }
        return RedirectToAction("Index", "Cards");
    }
}