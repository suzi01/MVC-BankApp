using AutoMapper;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Data;
using Microsoft.EntityFrameworkCore;

namespace BankingWeb.Core.Services.Customers;

public class CustomerServices(ApplicationDbContext context, IMapper mapper) : ICustomerServices
{
    
    public async Task<CustomerDetailsVM?> GetCustomer(string id) 
    {
        var details = await context.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (details == null)    
        {
            return null;
        }
        var mappedDetails = mapper.Map<CustomerDetailsVM>( details);
        return mappedDetails;
    }

    public async Task<ServiceResult> UpdateCustomerDetails(string customerId, UpdateDetailsVM updateDetailsVm)
    {
        var customer = await context.Users.FirstOrDefaultAsync(u => u.Id == customerId);
        if (customer == null)
        {
            return ServiceResult.Fail(ServiceError.NotFound);
        }
        mapper.Map(updateDetailsVm, customer);
        context.Users.Update(customer);
        await context.SaveChangesAsync();
        return ServiceResult.Success();
    }
}