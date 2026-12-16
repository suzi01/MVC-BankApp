using AutoMapper;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Models.Customer;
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

    public async Task<IdentityResult> ChangePassword(ChangePasswordVM model, string customerId)
    {
        var user = await userManager.FindByIdAsync(customerId);
        if(user == null){ 
            return IdentityResult.Failed(); 
        }
        var result = await userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword); 
        if(result.Succeeded)
        {
            await signInManager.RefreshSignInAsync(user);
        }
        return result;
    }

    public async Task<ServiceResult> CloseAccount(string customerId)
    {
        var user = await userManager.FindByIdAsync(customerId);
        if(user != null)
        {
            var account = context.Accounts.FirstOrDefault(a => a.UserId == user.Id);
            if(account == null)
            {
                return ServiceResult.Fail(ServiceError.NotFound);
            }
            var validCards = account?.Cards?.Where(c => c.StatusTypeId == (int)CardStatusEnum.Active && c.Balance == 0);
            if(validCards?.Any() != true) 
            {
                return ServiceResult.Fail(ServiceError.Invalid);
            }
            foreach(var card in validCards)
                card.StatusTypeId = (int)CardStatusEnum.Inactive;
        }
        return ServiceResult.Success();
    }

    private async Task<ServiceResult> UpdateEmail(Customer user, string email)
    {
        var emailExists = await userManager.FindByEmailAsync(email);
        if(emailExists != null && emailExists.Id != user.Id)
        {
            return ServiceResult.Fail(ServiceError.EmailTaken);
        }
        var result = await userManager.SetEmailAsync(user, email);
        return result.Succeeded ? ServiceResult.Success() : ServiceResult.Fail(ServiceError.Invalid);
    }

    public async Task<ServiceResult> UpdateUserDetails(string customerId, UpdateDetailsVM updateDetails)
    {
        var user = await userManager.FindByIdAsync(customerId);
        if(user == null)
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }

        var emailChanged = !string.Equals(user.Email, updateDetails.Email, StringComparison.OrdinalIgnoreCase);
        if(emailChanged)
        {
            if(!string.Equals(updateDetails.Email, updateDetails.ConfirmEmail, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Fail(ServiceError.EmailMismatch);
            }
            var result = await UpdateEmail(user, updateDetails.Email);
            if(!result.Succeeded)
            {
                return result;
            }
        }

        // UserName, DateOfBirth and Id are deliberately not editable (§6B).
        user.FirstName = updateDetails.FirstName;
        user.LastName = updateDetails.LastName;
        user.PhoneNumber = updateDetails.PhoneNumber;
        user.Address1 = updateDetails.Address1 ?? string.Empty;
        user.Address2 = updateDetails.Address2;
        user.City = updateDetails.City;
        user.Postcode = updateDetails.Postcode;

        var update = await userManager.UpdateAsync(user);
        if(!update.Succeeded) 
        {
            return ServiceResult.Fail(ServiceError.Invalid);
        }
        return ServiceResult.Success();
    }
}