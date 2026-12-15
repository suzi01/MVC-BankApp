using System.Net;
using BankingWeb.Core.Models.Card;
using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests.Helpers;
using Microsoft.AspNetCore.Identity;

namespace BankingWeb.Tests.Integration_Tests;

[Collection("Database")]
public class CardsIntegrationTests(BankingWebApplicationFactory factory) : IAsyncLifetime
{
    private const string SeededCustomerId = "408aa945-3d84-4421-8342-7269ec64d949";
    
    private readonly ChangePinVM _validChangePin = new()
    {
        Id = 1,
        OldPin = "1234",
        NewPin = "5678",
        ConfirmNewPin = "5678"
    };

    private readonly BankingWebApplicationFactory _factory = factory;
    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    
    [Fact]
    public async Task Cards_WhenNotLoggedIn_RedirectsToLogin()
    {
        using var client = CreateClientHelper.CreateClient(_factory);

        var response = await client.GetAsync("/Cards");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task Cards_Create_RendersConfirmationWithPinAndNoStore()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");

        var response = await client.PostAsync("/Cards/Create", FormTokenHelper.FormWithToken(token));

        // Rendered directly from the POST: no redirect, so the PIN never appears in a URL.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Your PIN is:", html);
    }

    [Fact]
    public async Task Cards_CreateWithoutToken_ReturnsBadRequest()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var response = await client.PostAsync("/Cards/Create", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Cards_Details_ReturnsView()
    {
        await new SeedData(_factory).SeedCardAsync();
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        
        var response = await client.GetAsync("/Cards/Details/1");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    [Fact]
    public async Task Cards_DetailsForNonExistentCard_ReturnsNotFound()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        
        var response = await client.GetAsync("/Cards/Details/25");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cards_CustomerWithWrongId_RereturnsNotFound()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var response = await client.GetAsync("/Cards/Details/1");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cards_ChangePinWithValidData_RedirectsOnSuccess()
    {
        var hasher = new PasswordHasher<Customer>();
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync(pin: hasher.HashPassword(null!, _validChangePin.OldPin));
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("OldPin", _validChangePin.OldPin),
            new KeyValuePair<string, string>("NewPin", _validChangePin.NewPin),
            new KeyValuePair<string, string>("ConfirmNewPin", _validChangePin.ConfirmNewPin),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        });


        var response = await client.PostAsync($"/Cards/ChangePin/{card.Id}", content: content);
        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task Cards_ChangePinWithInvalidModel_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        await new SeedData(_factory).SeedCardAsync();
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");

        var response = await client.PostAsync("/Cards/ChangePin",  FormTokenHelper.FormWithToken(token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Cards_ChangePinWithInvalidData_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("OldPin", _validChangePin.OldPin),
            new KeyValuePair<string, string>("NewPin", _validChangePin.NewPin),
            new KeyValuePair<string, string>("ConfirmNewPin", _validChangePin.ConfirmNewPin),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        });


        var response = await client.PostAsync($"/Cards/ChangePin/{card.Id}", content: content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Cards_ChangePinWithNonMatchingPins_ReturnsView()
    {
        var card = await new SeedData(_factory).SeedCardAsync();
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("OldPin", _validChangePin.OldPin),
            new KeyValuePair<string, string>("NewPin", _validChangePin.NewPin),
            new KeyValuePair<string, string>("ConfirmNewPin", "0000"),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        });


        var response = await client.PostAsync($"/Cards/ChangePin/{card.Id}", content: content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Cards_ChangePinWithInvalidId_ReturnsNotFound()
    {
        var card = await new SeedData(_factory).SeedCardAsync();
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        
        await AntiforgeryHelper.GetTokenAsync(client, "/Cards");


        var response = await client.GetAsync($"/Cards/ChangePin/{card.Id + 1}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cards_Close_RedirectsOnSuccessToIndexView()
    {
        var card = await new SeedData(_factory).SeedCardAsync();
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);

        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");
        
        var response = await client.PostAsync($"/Cards/Close/{card.Id}", FormTokenHelper.FormWithToken(token));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task Cards_CloseUnknownCard_ReturnsNotFound()
    {
        var card = await new SeedData(_factory).SeedCardAsync();
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");

        var response = await client.PostAsync($"/Cards/Close/{card.Id + 1}", FormTokenHelper.FormWithToken(token));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cards_BlockAnotherCustomersCard_ReturnsNotFound()
    {
        var card = await new SeedData(_factory).SeedCardAsync();
        using var client = CreateClientHelper.CreateClient(_factory,"other-customer");
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Cards");
        var response = await client.PostAsync($"/Cards/Block/{card.Id}", FormTokenHelper.FormWithToken(token));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode); 
    }

}