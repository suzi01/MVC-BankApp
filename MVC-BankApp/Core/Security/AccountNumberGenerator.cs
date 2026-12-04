
namespace MVC_BankApp.Core.Security;

public static class AccountNumberGenerator
{
    private static readonly Random _random = new();

    public static string GenerateAccountNumber()
    {
        var weights = new int[] {2,3,4,5,8,7,8};
        var randomAccountNum = _random.Next(1000000, 9999999);
        var accountNumStr = randomAccountNum.ToString();
        var weighedSum = 0;
        for (var i = 0; i < accountNumStr.Length; i++)
        {
            weighedSum += (int)Char.GetNumericValue(accountNumStr[i]) * weights[weights.Length - 1 - i];
        }
        var checkDigit = (11 - (weighedSum % 11)) % 11;

        if (checkDigit == 10)
        {
            checkDigit = 0;
        }
        return accountNumStr + checkDigit;
    }
}