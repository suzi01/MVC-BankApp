using System.ComponentModel.DataAnnotations;

namespace BankingWeb.Core.Models.Customer;

public class UpdateDetailsVM
{
    public string Id { get; set; } = String.Empty;
    [Display(Name = "First Name")]
    [Required]
    [StringLength(50)]
    public string FirstName  { get; set; } = String.Empty;
    [Display(Name = "Last Name")]
    [Required]
    [StringLength(50)]
    public string LastName { get; set; } = String.Empty;
    [EmailAddress]
    [Required]
    [StringLength(50)]
    public string Email  { get; set; } = String.Empty;
    [Display(Name = "Confirm new email")]
    [EmailAddress]
    [StringLength(50)]
    public string? ConfirmEmail  { get; set; }
    [StringLength(20)]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber  { get; set; }
    [Display(Name = "Address Line 1")]
    [Required]
    [StringLength(50)]
    public string? Address1  { get; set; } = String.Empty;
    [Display(Name = "Address Line 2 (optional)")]
    [StringLength(50)]
    public string? Address2   { get; set; }
    [Required]
    [StringLength(20)]
    public string City { get; set; } = String.Empty;
    [Required]
    [StringLength(8)]
    [RegularExpression(@"^[A-Za-z]{1,2}\d[A-Za-z\d]?\s?\d[A-Za-z]{2}$", ErrorMessage = "Enter a valid UK postcode.")]
    public string Postcode { get; set; } = String.Empty;
}