using System.Net;
using BankingWeb.Core.Models.Account;
using BankingWeb.Tests.Integration_Tests.Helpers;
namespace BankingWeb.Tests.Integration_Tests;

[Collection("Database")]
public class AccountsIntegrationTests(BankingWebApplicationFactory factory) : IAsyncLifetime
{
    private readonly LoginVM _validLogin = new()
    {
        Username = "testuser1@localhost.com",
        Password = "Password123!",
        RememberMe = true
    };

    private readonly RegisterVM _validRegister = new()
    {
        Username = "testuser1@localhost.com",
        Email = "testuser1@localhost.com",
        Password = "Password123!",
        ConfirmPassword = "Password123!",
        PhoneNumber = "0123456789",
        FirstName = "Tom",
        LastName = "Harris",
        DateOfBirth = new DateOnly(1950, 12, 01),
        Address1 = "123 Main St",
        Address2 = "",
        City = "London",
        Postcode = "LN1 1HY"
    };
    private readonly BankingWebApplicationFactory _factory = factory;

    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    
    [Fact]
    public async Task Account_Login_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory);
        var response = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Account_LoginModelValid_RedirectsToCardsIndexView()
    {
        using var client = CreateClientHelper.CreateClient(_factory);

        var customer = await new SeedData(_factory).SeedCustomerAsync(password:_validLogin.Password);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Account/Login");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Password", _validLogin.Password),
            new KeyValuePair<string, string>("Username", customer.UserName),
            new KeyValuePair<string, string>("RememberMe", "true")
        ]);


        var response = await client.PostAsync($"/Account/Login/", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task Account_LoginInvalid_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory);

        var customer = await new SeedData(_factory).SeedCustomerAsync(password:_validLogin.Password);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Account/Login");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Password", _validLogin.Password),
            new KeyValuePair<string, string>("Username", "wrong"),
            new KeyValuePair<string, string>("RememberMe", "true")
        ]);


        var response = await client.PostAsync($"/Account/Login/", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Account_LoginAfterFiveAttempts_LocksOut()
    {
        using var client = CreateClientHelper.CreateClient(_factory);
        var customer = await new SeedData(_factory).SeedCustomerAsync(password:_validLogin.Password);
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Account/Login");
        for (int i = 0; i < 5; i++)
        {
            await client.PostAsync($"/Account/Login/", new FormUrlEncodedContent(
                [
                    new KeyValuePair<string, string>("__RequestVerificationToken", token),
                    new KeyValuePair<string, string>("Password", "wrong"),
                    new KeyValuePair<string, string>("Username", customer.UserName)
                ]));
        }
        var response = await client.PostAsync($"/Account/Login/", new FormUrlEncodedContent(
            [
                new KeyValuePair<string, string>("__RequestVerificationToken", token),
                new KeyValuePair<string, string>("Password", _validLogin.Password),
                new KeyValuePair<string, string>("Username", customer.UserName)
            ]));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("locked", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Account_Register_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory);
        var response = await client.GetAsync("/Account/Register");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Account_RegisterWithValidRegisterModel_RedirectsToCardIndexView()
    {
        using var client = CreateClientHelper.CreateClient(_factory);
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Account/Register");
        var content = new FormUrlEncodedContent(
        [
        
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("FirstName", _validRegister.FirstName),
            new KeyValuePair<string, string>("LastName", _validRegister.LastName),
            new KeyValuePair<string, string>("Username", _validRegister.Username),
            new KeyValuePair<string, string>("Password", _validRegister.Password),
            new KeyValuePair<string, string>("ConfirmPassword", _validRegister.Password),
            new KeyValuePair<string, string>("Email", _validRegister.Email),
            new KeyValuePair<string, string>("DateOfBirth", _validRegister.DateOfBirth.ToString("yyyy-MM-dd")),
            new KeyValuePair<string, string>("Address1", _validRegister.Address1),
            new KeyValuePair<string, string>("City", _validRegister.City),
            new KeyValuePair<string, string>("Postcode", _validRegister.Postcode),
            new KeyValuePair<string, string>("Username", _validRegister.Username)  
            
        ]);
        var response = await client.PostAsync($"/Account/Register", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task Account_RegisterWithInvalidModel_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory);

        await new SeedData(_factory).SeedCustomerAsync(password:_validLogin.Password);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Account/Register");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("FirstName", ""),
        ]);


        var response = await client.PostAsync($"/Account/Register", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Account_Logout_ReturnsRedirect()
    {
        using var client = CreateClientHelper.CreateClient(_factory);

        await new SeedData(_factory).SeedCustomerAsync(password:_validLogin.Password);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Account/Register");
        var response = await client.PostAsync("/Account/Logout", FormTokenHelper.FormWithToken(token));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

}