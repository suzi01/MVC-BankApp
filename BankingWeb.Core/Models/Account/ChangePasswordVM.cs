using System.ComponentModel.DataAnnotations;

namespace BankingWeb.Core.Models.Account
{
    public class ChangePasswordVM
    {
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Current password")]
        [MinLength(6)]
        public string OldPassword { get; set; } 
        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "New password")]
        [MinLength(6)]
        public string NewPassword { get; set; }
        [Required]
        [Compare("NewPassword", ErrorMessage="Passwords must match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm new password")]
        public string ConfirmPassword { get; set; }
    }
}