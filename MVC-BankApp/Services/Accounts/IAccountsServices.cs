using Microsoft.AspNetCore.Identity;
using MVC_BankApp.Models.Account;

namespace MVC_BankApp.Services.Accounts;

public interface IAccountsServices
{
    Task<IdentityResult?> RegisterNewCustomerAndAccount(RegisterVM model);
    
    Task<SignInResult> LoginUser(LoginVM model);
    
    Task LogoutUser();
}