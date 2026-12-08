using Xunit;
using MVC_BankApp.Core.Security;

namespace BankingWeb.Tests.Unit_Tests;
public class GenerateCardNumberTests
{
    [Fact]
    public void Generated_Cardnumber_should_be_16_digits()
    {
        var cardNumber = CardNumberGenerator.GenerateCardNumber();
        Assert.Equal(16, cardNumber.Length);
    }

    [Fact]
    public void Generated_Cardnumber_should_only_contain_digits()
    {
        var cardNumber = CardNumberGenerator.GenerateCardNumber();
        Assert.Matches(@"^\d+$", cardNumber);
    }

    [Fact]
    public void Generated_Cardnumber_should_start_with_400000()
    {
        var cardNumber = CardNumberGenerator.GenerateCardNumber();
        Assert.StartsWith("400000", cardNumber);
    }

    [Fact]
    public void Generated_Cardnumber_should_be_unique()
    {
        var cardNumber1 = CardNumberGenerator.GenerateCardNumber();
        var cardNumber2 = CardNumberGenerator.GenerateCardNumber();
        Assert.NotEqual(cardNumber1, cardNumber2);
    }

    [Fact]
    public void Generated_Cardnumber_should_have_valid_luhn_checksum()
    {
        var cardNumber = CardNumberGenerator.GenerateCardNumber();
        Assert.True(IsValidLuhn(cardNumber));
    }

    

    private bool IsValidLuhn(string cardNumber)
    {
        int sum = 0;
        bool alternate = false;
        for (int i = cardNumber.Length - 1; i >= 0; i--)
        {
            int n = int.Parse(cardNumber[i].ToString());
            if (alternate)
            {
                n *= 2;
                if (n > 9)
                    n -= 9;
            }
            sum += n;
            alternate = !alternate;
        }
        return (sum % 10 == 0);
    }
}