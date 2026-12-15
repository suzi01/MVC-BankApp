using BankingWeb.Core.Models.Customer;
using BankingWeb.Data;

namespace BankingWeb.Core.Services.Customers;

public interface ICustomerServices
{
    Task<CustomerDetailsVM?> GetCustomer(string id);
    Task<ServiceResult> UpdateCustomerDetails(string customerId, UpdateDetailsVM updateDetailsVm);
}