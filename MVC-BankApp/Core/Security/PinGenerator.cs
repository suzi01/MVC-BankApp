namespace MVC_BankApp.Core.Security;

public static class PinGenerator
{
    private static readonly Random _random = new();

    public static string GeneratePin()
    {
        var pin = _random.Next(1000, 9999);
        return pin.ToString();
    }
}