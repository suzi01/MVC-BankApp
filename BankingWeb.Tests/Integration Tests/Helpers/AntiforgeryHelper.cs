using System.Text.RegularExpressions;

namespace BankingWeb.Tests.Integration_Tests.Helpers;

public partial class AntiforgeryHelper
{
    public static async Task<string> GetTokenAsync(HttpClient client, string pageUrl)
    {
        var html = await client.GetStringAsync(pageUrl);

        var match = MyRegex().Match(html);

        if (!match.Success)
            throw new InvalidOperationException(
                $"No anti-forgery token found on {pageUrl}. Does the page contain a POST form?");

        return match.Groups[1].Value;
    }

    [GeneratedRegex(@"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""")]
    private static partial Regex MyRegex();
}