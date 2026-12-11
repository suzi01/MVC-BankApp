using System.ComponentModel.DataAnnotations;

namespace BankingWeb.Web.Core.Validation;  

public class TwoDecimalPlacesAttribute : ValidationAttribute
{
    public TwoDecimalPlacesAttribute()
    {
        ErrorMessage = "Amount can have at most 2 decimal places";
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is decimal amount && decimal.Round(amount, 2) != amount)
        {
            return new ValidationResult(ErrorMessage);
        }
        return ValidationResult.Success;
    }
}