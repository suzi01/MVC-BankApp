using System.Net;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests.Helpers;
using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BankingWeb.Tests.Integration_Tests;

[Collection("Database")]
public class TransactionsIntegrationTests(BankingWebApplicationFactory factory) : IAsyncLifetime
{
    private const string SeededCustomerId = "408aa945-3d84-4421-8342-7269ec64d949";

    private readonly AmountVM _validAmountVm = new()
    {
        Amount = 100M,
    };

    private static TransferVM ValidTransferVm (int id = 1, string recipientAccount = "123422122", decimal amount = 50M) => new TransferVM
    {
        Id = id,
        Amount = amount,
        RecipientAccount = recipientAccount
    };

    private readonly BankingWebApplicationFactory _factory = factory;
    public Task InitializeAsync() => _factory.ResetDataAsync();
    public Task DisposeAsync() => Task.CompletedTask;
    
    [Fact]
    public async Task Transactions_WhenLoggedIn_ReturnsView()
    {
        using var client =  CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();

        var response = await client.GetAsync($"/Transactions/Deposit/{card.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WhenDepositModelIsValid_RedirectsToDetailsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Deposit");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", _validAmountVm.Amount.ToString()),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        });
    
        var response = await client.PostAsync($"/Transactions/Deposit/{card.Id}",  content);
    
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task Transactions_WhenMoneyDepositSucceeds_RedirectsToDetails()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync(balance: 0M);
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Deposit");
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", "12.34"),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        ]);
        var response = await client.PostAsync($"/Transactions/Deposit/{card.Id}", content);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        //check balance updated
        var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var updatedCard = await db.Cards.FirstOrDefaultAsync(c => c.Id == card.Id);
        Assert.Equal(12.34M, updatedCard.Balance);
    }
    
    [Fact]
    public async Task Transactions_WhenDepositModelIsInValid_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Deposit");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        });
    
        var response = await client.PostAsync($"/Transactions/Deposit/{card.Id}",  content);
    
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_DepositToAnotherCustomersCard_ReturnsNotFound()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Deposit");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", _validAmountVm.Amount.ToString()),
            new KeyValuePair<string, string>("Id", (card.Id + 1).ToString())
        ]);
    
        var response = await client.PostAsync($"/Transactions/Deposit/{card.Id}",  content);
    
        // A card the customer doesn't own (or that doesn't exist) is a 404, so existence isn't revealed (PRD §6.2).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WithdrawWhenLoggedIn_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();

        var response = await client.GetAsync($"/Transactions/Withdraw/{card.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WhenWithdrawModelIsValid_RedirectsToDetailsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync(balance: 200M);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Withdraw");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", _validAmountVm.Amount.ToString()),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        ]);
    
        var response = await client.PostAsync($"/Transactions/Withdraw/{card.Id}",  content);
    
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WhenWithdrawModelIsInValid_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Withdraw");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Id", card.Id.ToString()),
        });
    
        var response = await client.PostAsync($"/Transactions/Withdraw/{card.Id}",  content);
    
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WithdrawWithInsufficientFunds_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync(balance: 10M);
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Withdraw");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", "20"),
            new KeyValuePair<string, string>("Id", card.Id.ToString())
        ]);
    
        var response = await client.PostAsync($"/Transactions/Withdraw/{card.Id}",  content);
    
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Transactions_TransferWhenLoggedIn_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();

        var response = await client.GetAsync($"/Transactions/Transfer/{card.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Transactions_WhenTransferModelIsValid_RedirectsToDetailsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var fromCard = await new SeedData(_factory).SeedCardAsync(balance: 200M);
        var toCard = await new SeedData(_factory).SeedCardAsync(cardNumber: "87654321", accountNumber: "123422122");
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Transfer");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", ValidTransferVm().Amount.ToString()),
            new KeyValuePair<string, string>("RecipientAccount", toCard.AccountNumber),
            new KeyValuePair<string, string>("Id", fromCard.Id.ToString())
        ]);
    
        var response = await client.PostAsync($"/Transactions/Transfer/{fromCard.Id}",  content);
    
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WhenTransferModelIsInValid_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Transfer");
        
        var content = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Id", card.Id.ToString()),
        });
    
        var response = await client.PostAsync($"/Transactions/Transfer/{card.Id}",  content);
    
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
    
    [Fact]
    public async Task Transactions_WhenTransferDataIsInValid_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var fromCard = await new SeedData(_factory).SeedCardAsync(balance: 10M);
        var toCard = await new SeedData(_factory).SeedCardAsync(cardNumber: "87654321", accountNumber: "123422122");
        
        var token = await AntiforgeryHelper.GetTokenAsync(client, "/Transactions/Transfer");
        
        var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("__RequestVerificationToken", token),
            new KeyValuePair<string, string>("Amount", "2000"),
            new KeyValuePair<string, string>("RecipientAccount", toCard.AccountNumber),
            new KeyValuePair<string, string>("Id", (fromCard.Id + 1).ToString())
        ]);
    
        var response = await client.PostAsync($"/Transactions/Transfer/{fromCard.Id}",  content);
    
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    [Fact]
    public async Task Transactions_WhenUserRequestsTransactions_ReturnsView()
    {
        using var client = CreateClientHelper.CreateClient(_factory,SeededCustomerId);
        var card = await new SeedData(_factory).SeedCardAsync();

        var response = await client.GetAsync($"/Transactions/History/{card.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}