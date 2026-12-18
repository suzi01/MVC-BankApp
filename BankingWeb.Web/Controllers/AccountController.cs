using System.Security.Claims;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Services;
using BankingWeb.Core.Services.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;



namespace BankingWeb.Web.Controllers;

[Authorize]
public class AccountController(IAccountsServices accountsServices):Controller
{
    
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }
    
    [HttpPost]
    [AllowAnonymous]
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
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError("", "This account is closed");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
            }
            
        }
        
        return View(model);
    }
    
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        return View();
    }

    
    [HttpPost]
    [AllowAnonymous]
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
    [ValidateAntiForgeryToken]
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
            foreach (var error in result.Errors)
            { 
                ModelState.AddModelError("", error.Description); 
            }
            return View(model);
        }
        return RedirectToAction("PasswordChangedSuccess");
    }

    [HttpGet]
    public IActionResult CloseAccount()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseAccount(CloseAccountVM model)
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
        var result = await accountsServices.CloseAccount(customerId, model);

        if(result.Succeeded)
        {
            await accountsServices.LogoutUser();
            return RedirectToAction("Index", "Home");
        }   
        switch(result.Error)
        {
            case ServiceError.WrongPassword:
                ModelState.AddModelError("", "Wrong password");
                return View(model);
            case ServiceError.HasBalance:
                ModelState.AddModelError("", "All cards must have a £0 balance before you can close your account");
                return View(model);
            case ServiceError.NotFound:
                return NotFound();
            default:
            ModelState.AddModelError("", "Error closing account");
                return View(model);
        }
    }
}