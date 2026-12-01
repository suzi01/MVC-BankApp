using System.ComponentModel.DataAnnotations;

namespace MVC_BankApp.Models.Account;

public class LoginVM
{
    [Required]
    public string Username { get; set; } = string.Empty;
    
    [Required]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }
    
}