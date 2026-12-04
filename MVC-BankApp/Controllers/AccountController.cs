using Microsoft.AspNetCore.Identity;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Account;

namespace MVC_BankApp.Controllers;
using Microsoft.AspNetCore.Mvc;
using MVC_BankApp.Services.Cards;

public class AccountController:Controller
{
    private readonly UserManager<Customer> _userManager;
    private readonly SignInManager<Customer> _signInManager;

    private readonly ApplicationDbContext _context;

    public AccountController(UserManager<Customer> userManager, SignInManager<Customer> signInManager, ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }
    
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
            var result = await _signInManager.PasswordSignInAsync(model.Username, model.Password, model.RememberMe, lockoutOnFailure: true);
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
            var user = new Customer
            {
                UserName = model.Username, 
                Email = model.Email,
                FirstName = model.FirstName,
                LastName = model.LastName,
                Address1 = model.Address1,
                Address2 = model.Address2,
                City = model.City,
                Postcode = model.Postcode,
                EmailConfirmed = true,
                DateOfBirth = model.DateOfBirth,
                DateCreated = DateTime.UtcNow,
                PhoneNumber = model.PhoneNumber
            };

            var account = new Account
            {
                UserId =user.Id,
                Cards = new List<Card>(),
                CreatedAt = DateTime.UtcNow,
                StatusTypeId = (int)CardStatusEnum.Active
            };
            var result = await _userManager.CreateAsync(user, model.Password);
            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "User");
                await _signInManager.SignInAsync(user, isPersistent: false);
                _context.Accounts.Add(account);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "Cards");
            }
            else
            {
                foreach (var error in result.Errors)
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
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}