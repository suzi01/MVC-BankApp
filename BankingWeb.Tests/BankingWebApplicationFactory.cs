using BankingWeb.Data;
using BankingWeb.Tests.Integration_Tests;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace BankingWeb.Tests;

// Starts a throwaway SQL Server container for the test run (PRD §6.8), migrates it, and points the app at it.
// Shared by every class in the "Database" collection (see DatabaseCollection), so the container starts once per run.
// Needs Docker running. On Apple Silicon, Docker Desktop needs "Use Rosetta for x86_64/amd64 emulation".
public class BankingWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public async Task InitializeAsync()
    {
        await _sqlServer.StartAsync();

        // Build the schema (including migration seed data) before any test touches the app.
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(_sqlServer.GetConnectionString())
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.MigrateAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlServer.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Program.cs and AddDataServices both read "BankingDb", so overriding it is enough to use the container.
        // This also means the tests no longer need user-secrets or a .env password.
        builder.UseSetting("ConnectionStrings:BankingDb", _sqlServer.GetConnectionString());

        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName, _ => { });
        });
    }

    public async Task ResetDataAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.Transactions.ExecuteDeleteAsync();
        await db.Cards.ExecuteDeleteAsync();
        await db.Accounts.ExecuteDeleteAsync();

        // Remove users created by tests, keeping the customer seeded by the migration.
        await db.Users.Where(u => u.Id != Integration_Tests.Helpers.SeedData.SeededCustomerId).ExecuteDeleteAsync();

        await db.Database.ExecuteSqlRawAsync(
            "DBCC CHECKIDENT ('Transactions', RESEED, 0);" +
            "DBCC CHECKIDENT ('Cards', RESEED, 0);" +
            "DBCC CHECKIDENT ('Accounts', RESEED, 0);");
    }
}

// One factory (and so one container) shared by every test class marked [Collection("Database")].
[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<BankingWebApplicationFactory>;
