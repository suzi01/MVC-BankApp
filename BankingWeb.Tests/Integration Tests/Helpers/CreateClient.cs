using Microsoft.AspNetCore.Mvc.Testing;

namespace BankingWeb.Tests.Integration_Tests.Helpers;

public class CreateClientHelper
{
    public static HttpClient CreateClient( WebApplicationFactory<Program> factory, string? userId = null )
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        if (userId != null)
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId);

        return client;
    }
}