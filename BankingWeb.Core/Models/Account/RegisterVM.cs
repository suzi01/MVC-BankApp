using System.ComponentModel.DataAnnotations;

namespace BankingWeb.Core.Models.Account;

public class RegisterVM
{
    [Required]
    [Display(Name = "First Name")]
    public string FirstName { get; set; }
    
    [Required]
    [Display(Name = "Last Name")]
    public string LastName { get; set; }
    
    [Required]
    public string Username { get; set; }
    
    [Required]
    public DateOnly DateOfBirth { get; set; }
    
    [Required]
    [EmailAddress]
    public string Email { get; set; }
    
    [Required]  
    [DataType(DataType.Password)]
    public string Password { get; set; }
    
    [Required]
    [DataType(DataType.Password)]
    [Compare("Password")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; }
    
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }
    
    [Required]
    [Display(Name = "Address Line 1")]
    public string Address1 { get; set; }
    
    [Display(Name = "Address Line 2")]
    public string? Address2 { get; set; }
    [Required]
    public string City { get; set; }
    [Required]
    [RegularExpression(@"^[A-Za-z]{1,2}\d[A-Za-z\d]?\s?\d[A-Za-z]{2}$", ErrorMessage = "Enter a valid UK postcode.")]
    public string Postcode { get; set; } 
}