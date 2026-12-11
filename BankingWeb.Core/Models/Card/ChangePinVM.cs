namespace BankingWeb.Core.Models.Card;

using System.ComponentModel.DataAnnotations;
public class ChangePinVM
{
    public int Id { get; set; }
    [Required]
    [Display(Name = "Current PIN")]

    public string OldPin { get; set; } = string.Empty;
    [Required]
    [Display(Name = "New PIN")]
    [RegularExpression(@"^\d{4}$", ErrorMessage = "PIN must be 4 digits")]
    public string NewPin { get; set; } = string.Empty;
    [Required]
    [Display(Name = "Confirm New PIN")]
    [Compare(nameof(NewPin), ErrorMessage = "New PIN and confirmation do not match.")]
    public string ConfirmNewPin { get; set; } = string.Empty;
}