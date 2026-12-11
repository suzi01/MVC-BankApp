using System.ComponentModel.DataAnnotations;
using BankingWeb.Web.Core.Validation;

namespace BankingWeb.Core.Models.Transaction;

public class TransferVM
{
    public int Id { get; set; }
    [Required(ErrorMessage = "Recipient account is required")]
    public string RecipientAccount { get; set; } = string.Empty;
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    [TwoDecimalPlaces(ErrorMessage = "Amount must have at most two decimal places")]
    public decimal Amount { get; set; }
}