using BankingWeb.Core.Models.Account;
using Microsoft.AspNetCore.Identity;

namespace BankingWeb.Core.Services.Accounts;

public interface IAccountsServices
{
    Task<IdentityResult?> RegisterNewCustomerAndAccount(RegisterVM model);
    
    Task<SignInResult> LoginUser(LoginVM model);
    
    Task LogoutUser();
}