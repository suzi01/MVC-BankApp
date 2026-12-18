using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Models.Customer;
using Microsoft.AspNetCore.Identity;

namespace BankingWeb.Core.Services.Accounts;

public interface IAccountsServices
{
    Task<IdentityResult?> RegisterNewCustomerAndAccount(RegisterVM model);
    
    Task<SignInResult> LoginUser(LoginVM model);
    
    Task LogoutUser();
    Task<IdentityResult> ChangePassword(ChangePasswordVM model, string CustomerId);

    Task<ServiceResult> CloseAccount(string customerId, CloseAccountVM model);

    Task<ServiceResult> UpdateUserDetails(string customerId, UpdateDetailsVM updateDetails);
    
}