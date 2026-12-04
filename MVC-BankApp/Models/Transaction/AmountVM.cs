using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace MVC_BankApp.Models.Transaction;
using MVC_BankApp.Core.Validation;

public class AmountVM
{
    public int Id { get; set; }
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    [TwoDecimalPlaces(ErrorMessage = "Amount must have at most two decimal places")]
    public decimal Amount { get; set; }
}