using System.Reflection;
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
        builder.ConfigureTestServices(services =>
            {
                services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));

                string? connectionString = GetConnectionString();
                services.AddSqlServer<ApplicationDbContext>(connectionString);
                
                services.AddAutoMapper(cfg => { }, typeof(AutoMapperProfile));
                
                ApplicationDbContext dbContext = CreateDbContext(services);
                dbContext.Database.EnsureDeleted(); 
                dbContext.Database.Migrate();
            }
        );
        builder.ConfigureTestServices(services =>
        {
            // Make the Test scheme the default so [Authorize] and Challenge() use it
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.SchemeName, _ => { });

            // Also swap the real DB for in-memory/SQLite here, e.g.:
            // services.RemoveAll<DbContextOptions<AppDbContext>>();
            // services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase("tests"));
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
}