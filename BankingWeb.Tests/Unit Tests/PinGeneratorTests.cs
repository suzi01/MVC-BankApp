using MVC_BankApp.Core.Security;

namespace BankingWeb.Tests.Unit_Tests
{
    public class PinGeneratorTests
    {
        [Fact]
        public void GeneratePin_ShouldReturnFourDigitPin()
        {
            // Act
            var pin = PinGenerator.GeneratePin();

            // Assert
            Assert.Matches(@"^\d{4}$", pin);
        }

        [Fact]
        public void GeneratePin_ShouldReturnDifferentPinsOnSubsequentCalls()
        {
            // Act
            var pin1 = PinGenerator.GeneratePin();
            var pin2 = PinGenerator.GeneratePin();

            // Assert
            Assert.NotEqual(pin1, pin2);
        }

    }
}