using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MVC_BankApp.Data;

public class Customer : IdentityUser
{
    [Required]
    public string FirstName { get; set; }
    [Required]
    public string LastName { get; set; }
    [Required]
    public DateOnly DateOfBirth { get; set; }
    [Required]
    public DateTime DateCreated { get; set; }
    [Required]
    public string Address1 { get; set; }
    public string? Address2 { get; set; }
    [Required]
    public string City { get; set; }
    [Required]
    public string Postcode { get; set; }
    public List<Account> Accounts { get; set; } = new List<Account>();
}