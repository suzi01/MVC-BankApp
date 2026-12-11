using AutoMapper;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Data;
using Microsoft.AspNetCore.Identity;

namespace BankingWeb.Core.Services.Accounts;

public class AccountsServices(UserManager<Customer> userManager, SignInManager<Customer> signInManager,ApplicationDbContext context, IMapper mapper) : IAccountsServices
{
    public async Task<IdentityResult?> RegisterNewCustomerAndAccount(RegisterVM model)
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
        
        var newUser = mapper.Map<Customer>(user);
        newUser.EmailConfirmed = true;

        var account = new Account
        {
            UserId =user.Id,
            Cards = new List<Card>(),
            CreatedAt = DateTime.UtcNow,
            StatusTypeId = (int)CardStatusEnum.Active
        };
        var result = await userManager.CreateAsync(newUser, model.Password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(newUser, "User");
            await signInManager.SignInAsync(newUser, isPersistent: false);
            context.Accounts.Add(account);
            await context.SaveChangesAsync();
        }
        return result;
    }

    public async Task<SignInResult> LoginUser(LoginVM model)
    {
        return await signInManager.PasswordSignInAsync(model.Username, model.Password, model.RememberMe, lockoutOnFailure: true);
    }

    public async Task LogoutUser()
    {
        await signInManager.SignOutAsync();
    }
}