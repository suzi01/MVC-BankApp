using System.Reflection;
using BankingWeb.Core.Services.Accounts;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Core.Services.Customers;
using BankingWeb.Core.Services.Transactions;
using Microsoft.Extensions.DependencyInjection;

namespace BankingWeb.Core;

public static class BankingWebCoreServicesRegistration
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddAutoMapper(cfg => cfg.AddMaps(Assembly.GetExecutingAssembly()));
        services.AddScoped<ITransactionsService, TransactionsService > ();
        services.AddScoped<ICardsService, CardsService>();
        services.AddScoped<IAccountsServices, AccountsServices>();
        services.AddScoped<ICustomerServices, CustomerServices>();
        return services;
    }
}