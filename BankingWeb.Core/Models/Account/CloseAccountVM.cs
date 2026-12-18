namespace BankingWeb.Core.Models.Account;
using System.ComponentModel.DataAnnotations;
public class CloseAccountVM
{
    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}