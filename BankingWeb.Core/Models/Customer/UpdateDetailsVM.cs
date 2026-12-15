using System.ComponentModel.DataAnnotations;

namespace BankingWeb.Core.Models.Customer;

public class UpdateDetailsVM
{
    public string Id { get; set; }
    [Display(Name = "First Name")] 
    public string? FirstName  { get; set; }
    [Display(Name = "Last Name")]
    public string? LastName { get; set; }
    public string? Email  { get; set; }
    [Display(Name = "Confirm new email")]
    [Compare(nameof(Email), ErrorMessage = "New PIN and confirmation do not match.")]
    public string? ConfirmEmail  { get; set; }
    public string? PhoneNumber  { get; set; }
    [Display(Name = "Address Line 1")]
    public string? Address1  { get; set; } 
    [Display(Name = "Address Line 2 (optional)")]
    public string? Address2   { get; set; }
    public string? City { get; set; }
    public string? Postcode { get; set; }
}