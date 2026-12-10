namespace BankingWeb.Tests.Integration_Tests.Helpers;

public static class FormTokenHelper
{
    public static FormUrlEncodedContent FormWithToken(string token) =>
        new([ new KeyValuePair<string, string>("__RequestVerificationToken", token)]);

}