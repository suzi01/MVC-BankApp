
namespace MVC_BankApp.Core.Security;

public static class CardNumberGenerator
{
    private static readonly Random _random = new();
    private const string Nii = "400000";

    public static string GenerateCardNumber()
    {
        var randomAccountNum = _random.Next(100000000, 999999999);
        var accountNum = randomAccountNum.ToString();
        var unfinishedAccount = Nii + accountNum;
        var lastDigit = LuhnCard(unfinishedAccount);
        var cardNum = unfinishedAccount + lastDigit;
        return cardNum;
    }

        private static string LuhnCard(string cardNum)
    {
        var sum = 0;
        var cardNumLength = cardNum.Length;
        for(var i = 0; i < cardNum.Length; i++)
        {
            var character = cardNum[i];
            var x = (int)Char.GetNumericValue(character);
            var positionFromRight = cardNumLength - i;
            if (positionFromRight % 2 != 0)
            {
                x *=  2;
                if (x>9)
                {
                    x -= 9;
                }
            }
            sum += x;
        }
        var checkSum = (10-(sum % 10)) % 10;
        return checkSum.ToString();
    }
}