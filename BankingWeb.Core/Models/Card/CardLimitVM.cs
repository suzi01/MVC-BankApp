using System.ComponentModel.DataAnnotations;
using BankingWeb.Core.Validation;
namespace BankingWeb.Core.Models.Card;

public class CardLimitVM
{
    [Required]
    [Range(1, 10000, ErrorMessage = "Limit must be between 0.99 and 10000.01")]
    [TwoDecimalPlaces(ErrorMessage = "Amount must have at most two decimal places")]
    public decimal NewLimit { get; set; }
}