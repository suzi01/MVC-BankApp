using AutoMapper;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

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
        var user = await userManager.FindByNameAsync(model.Username);
        if(user == null)
        {
            return SignInResult.Failed;
        }
        // CheckPasswordSignInAsync records failed attempts and enforces lockout; UserManager.CheckPasswordAsync does not.
        var passwordResult = await signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);
        if(!passwordResult.Succeeded)
        {
            return passwordResult;
        }
        var account = await context.Accounts.FirstOrDefaultAsync(a => a.UserId == user.Id);
        if(account != null && account.StatusTypeId != (int)CardStatusEnum.Active)
        {
            return SignInResult.NotAllowed;
        }
        await signInManager.SignInAsync(user, model.RememberMe);
        return SignInResult.Success;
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

    public async Task<ServiceResult> CloseAccount(string customerId, CloseAccountVM model)
    {
        var user = await userManager.FindByIdAsync(customerId);
        if(user != null)
        {
            var matchingPassword = await userManager.CheckPasswordAsync(user, model.Password);
            if (!matchingPassword)
            {
                return ServiceResult.Fail(ServiceError.WrongPassword);
            }
            var account = await context.Accounts.Include(a => a.Cards).FirstOrDefaultAsync(a => a.UserId == user.Id);
            if(account == null)
            {
                return ServiceResult.Fail(ServiceError.NotFound);
            }
            // TODO: "every goal at £0, delete empty goals";
            var hasBalance = account.Cards.Any(c => c.StatusTypeId == (int)CardStatusEnum.Active && c.Balance != 0);
            if(hasBalance) 
            {
                return ServiceResult.Fail(ServiceError.HasBalance);
            }
            foreach(var card in account.Cards)
            {
                card.StatusTypeId = (int)CardStatusEnum.Inactive;
            }
            
            account.StatusTypeId = (int)CardStatusEnum.Inactive;
            await context.SaveChangesAsync();
            return ServiceResult.Success();
        }
        return ServiceResult.Fail(ServiceError.NotFound);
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