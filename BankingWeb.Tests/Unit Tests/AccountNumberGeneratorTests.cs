using MVC_BankApp.Core.Security;

namespace BankingWeb.Tests.Unit_Tests
{
    public class AccountNumberGeneratorTests
    {
        [Fact]
        public void GenerateAccountNumber_ShouldReturnEightDigitAccountNumber()
        {
            // Act
            var accountNumber = AccountNumberGenerator.GenerateAccountNumber();

            // Assert
            Assert.Matches(@"^\d{8}$", accountNumber);
        }
        
        [Fact]
        public void GenerateAccountNumber_ShouldReturnDifferentAccountNumbersOnSubsequentCalls()
        {
            // Act
            var accountNumber1 = AccountNumberGenerator.GenerateAccountNumber();
            var accountNumber2 = AccountNumberGenerator.GenerateAccountNumber();

            // Assert
            Assert.NotEqual(accountNumber1, accountNumber2);
        }

        [Fact]
        public void GenerateAccountNumber_shouldUseModulusElevenForCheckDigit()
        {
            var weights = new int[] {2,3,4,5,8,7,8};
            // Act
            var accountNumber = AccountNumberGenerator.GenerateAccountNumber();

            // Assert
            var digits = accountNumber.Select(c => int.Parse(c.ToString())).ToArray();
            var checkDigit = digits.Last();
            var expectedCheckDigit = (11 - digits.Take(digits.Length - 1).Select((d, i) => d * weights[weights.Length - 1 - i]).Sum() % 11) % 11;
            if (expectedCheckDigit == 10)
            {
                expectedCheckDigit = 0;
            }
            Assert.Equal(expectedCheckDigit, checkDigit);
        }
    }
}