using AutoMapper;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Data;
using Microsoft.EntityFrameworkCore;

namespace BankingWeb.Core.Services.Customers;

public class CustomerServices(ApplicationDbContext context, IMapper mapper, IAccountsServices accountServices) : ICustomerServices
{
    
    public async Task<UpdateDetailsVM?> GetCustomer(string id)
    {
        var details = await context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (details == null)    
        {
            return null;
        }
        var mappedDetails = mapper.Map<UpdateDetailsVM>( details);
        return mappedDetails;
    }

    public async Task<ServiceResult> UpdateCustomerDetails(string customerId, UpdateDetailsVM updateDetailsVm)
    {
        var result = await accountServices.UpdateUserDetails(customerId, updateDetailsVm);
        return result;
    }
}