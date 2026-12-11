using System.ComponentModel.DataAnnotations;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Validation;
using BankingWeb.Data;
using Xunit;

namespace BankingWeb.Tests.Unit_Tests;


public class TwoDecimalAttributeTests
{
    [Fact]
    public void ValidatesTwoDecimals()
    {
        var customer = new AmountVM{Amount = 2.45M};

        var context = new ValidationContext(customer);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(customer, context, results, true);
        Assert.True(isValid);
    }

    [Fact]
    public void InvalidatesMoreThanTwoDecimals()
    {

        var customer = new AmountVM{Amount = 0.123M};
        var context = new ValidationContext(customer);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(customer, context, results, true);
        Assert.False(isValid);
    }

    [Fact]
    public void InvalidatesNegativeDecimals()
    {

        var customer = new AmountVM{Amount = -0.12M};
        var context = new ValidationContext(customer);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(customer, context, results, true);
        Assert.False(isValid);
    }

    [Fact]
    public void InvalidatesZero()
    {

        var customer = new AmountVM{Amount = 0M};
        var context = new ValidationContext(customer);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(customer, context, results, true);
        Assert.False(isValid);
    }
    
}