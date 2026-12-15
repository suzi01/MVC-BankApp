using System.ComponentModel.DataAnnotations;

namespace BankingWeb.Core.Models.Customer;

public class CustomerDetailsVM
{
    public string Id { get; set; } 

    [Display(Name = "First Name")] 
    public string FirstName  { get; set; } = string.Empty;
    
    [Display(Name = "Last Name")]
    public string LastName { get; set; } = string.Empty;
    public string Email  { get; set; } = string.Empty;
    public string? PhoneNumber  { get; set; }
    [Display(Name = "Address Line 1")]
    public string Address1  { get; set; } = string.Empty;
    [Display(Name = "Address Line 2 (optional)")]
    public string? Address2   { get; set; }
    public string City { get; set; } = string.Empty;
    public string Postcode { get; set; } = string.Empty;
}