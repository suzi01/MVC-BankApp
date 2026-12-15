using System.Net;
using BankingWeb.Tests.Integration_Tests.Helpers;

namespace BankingWeb.Tests.Integration_Tests;

[Collection("Database")]
public class CustomersIntegrationTests(BankingWebApplicationFactory factory):IAsyncLifetime
{
    private readonly BankingWebApplicationFactory _factory = factory;
    private const string SeededCustomerId = "408aa945-3d84-4421-8342-7269ec64d949";
    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Customer_CustomerDetails_ReturnsViewOnSuccess()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var response = await client.GetAsync($"/Customer/CustomerDetails/{customer.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    

    [Fact]
    public async Task Customer_CustomerDetails_ReturnsForbiddenForOtherCustomerId()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        var anotherCustomer = await new SeedData(_factory).SeedCustomerAsync(username:"anotherUser");
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var response = await client.GetAsync($"/Customer/CustomerDetails/{anotherCustomer.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Customer_CustomerDetails_ReturnsForbiddenForNoId()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var response = await client.GetAsync("/Customer/CustomerDetails");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Customer_UpdateDetails_ReturnsRedirectForPost()
    {
        
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var token = await AntiforgeryHelper.GetTokenAsync(client, $"/Customer/CustomerDetails/{customer.Id}");

        var content = new FormUrlEncodedContent(new[] 
        { 
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Id", customer.Id),
            new KeyValuePair<string, string>("FirstName", "Test")
        });

        var response = await client.PostAsync($"/Customer/UpdateDetails", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}