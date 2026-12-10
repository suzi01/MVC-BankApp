using BankingWeb.Tests.Integration_Tests;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MVC_BankApp.Data;
using MVC_BankApp.MappingProfiles;


namespace BankingWeb.Tests;

public class BankingWebApplicationFactory : WebApplicationFactory<Program>
{
    override protected void ConfigureWebHost(IWebHostBuilder builder)
    {
        
        builder.UseUrls("http://localhost:5035");
        builder.ConfigureServices((context,services) =>
            {
                services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));

                var connectionString = context.Configuration.GetConnectionString("BankingDbTesting");
                services.AddSqlServer<ApplicationDbContext>(connectionString);
                
                services.AddAutoMapper(cfg => { }, typeof(AutoMapperProfile));
                
                ApplicationDbContext dbContext = CreateDbContext(services);
                dbContext.Database.EnsureDeleted(); 
                dbContext.Database.Migrate();
            }
        );
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName, _ => { });
        });
    }

    private static string? GetConnectionString()
    {
        var configuration = new ConfigurationBuilder().AddJsonFile("appsettings.Test.json")
            .Build();
        var connString = configuration.GetConnectionString("BankingDbTesting");
        return connString;
    }

    private static ApplicationDbContext CreateDbContext(IServiceCollection services)
    {
        var serviceProvider = services.BuildServiceProvider();
        var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return dbContext;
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