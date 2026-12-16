using System.Net;
using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BankingWeb.Tests.Integration_Tests;

[Collection("Database")]
public class CustomersIntegrationTests(BankingWebApplicationFactory factory):IAsyncLifetime
{
    private readonly BankingWebApplicationFactory _factory = factory;
    private const string DetailsUrl = "/Customer/CustomerDetails";
    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static List<KeyValuePair<string, string>> ValidForm(string token, Customer customer) =>
    [
        new("__RequestVerificationToken", token),
        new("FirstName", "Test"),
        new("LastName", customer.LastName),
        new("Email", customer.Email!),
        new("City", customer.City),
        new("Postcode", "SW1A 1AA"),
        new("Address1", "123 Test Street"),
    ];

    private async Task<Customer> Reload(string id)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Users.AsNoTracking().SingleAsync(u => u.Id == id);
    }

    [Fact]
    public async Task Customer_CustomerDetails_ReturnsViewOnSuccess()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var response = await client.GetAsync(DetailsUrl);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Customer_UpdateDetails_RedirectsAndSaves()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var token = await AntiforgeryHelper.GetTokenAsync(client, DetailsUrl);

        var response = await client.PostAsync("/Customer/UpdateDetails", new FormUrlEncodedContent(ValidForm(token, customer)));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.EndsWith(DetailsUrl, response.Headers.Location!.OriginalString);
        var saved = await Reload(customer.Id);
        Assert.Equal("Test", saved.FirstName);
        Assert.Equal("123 Test Street", saved.Address1);
    }

    [Fact]
    public async Task Customer_UpdateDetails_IgnoresUsernameAndDateOfBirth()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var token = await AntiforgeryHelper.GetTokenAsync(client, DetailsUrl);

        var form = ValidForm(token, customer);
        form.Add(new("UserName", "Update_UserName"));
        form.Add(new("DateOfBirth", "2000-12-12"));

        var response = await client.PostAsync("/Customer/UpdateDetails", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var saved = await Reload(customer.Id);
        Assert.Equal(customer.UserName, saved.UserName);
        Assert.Equal(customer.DateOfBirth, saved.DateOfBirth);
    }

    [Fact]
    public async Task Customer_UpdateDetails_RejectsAnotherCustomersEmail()
    {
        var customer = await new SeedData(_factory).SeedCustomerAsync();
        var other = await new SeedData(_factory).SeedCustomerAsync(username: "anotherUser", email: "other@mail.com");
        using var client = CreateClientHelper.CreateClient(_factory, customer.Id);
        var token = await AntiforgeryHelper.GetTokenAsync(client, DetailsUrl);

        var form = ValidForm(token, customer);
        form.RemoveAll(kv => kv.Key == "Email");
        form.Add(new("Email", other.Email!));
        form.Add(new("ConfirmEmail", other.Email!));

        var response = await client.PostAsync("/Customer/UpdateDetails", new FormUrlEncodedContent(form));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("That email is already in use.", await response.Content.ReadAsStringAsync());
        Assert.Equal(customer.Email, (await Reload(customer.Id)).Email);
    }
}
