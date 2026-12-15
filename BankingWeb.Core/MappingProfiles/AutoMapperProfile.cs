using AutoMapper;
using BankingWeb.Core.Models.Account;
using BankingWeb.Core.Models.Card;
using BankingWeb.Core.Models.Customer;
using BankingWeb.Core.Models.Transaction;
using BankingWeb.Core.Services.Cards;
using BankingWeb.Core.Services.Transactions;
using BankingWeb.Data;

namespace BankingWeb.Core.MappingProfiles;

public class AutoMapperProfile:Profile
{
    public AutoMapperProfile()
    {
        CreateMap<Card, CardDetailsVM>()
        .ForMember(d => d.CardBalance, o => o.MapFrom(s => s.Balance.ToString("C")))
        .ForMember(d => d.CardStatus, o => o.MapFrom(s => ((CardStatusEnum)s.StatusTypeId).ToString()))
        .ForMember(d => d.CardNumber, o => o.MapFrom(s => s.CardNumber.Substring(s.CardNumber.Length - 4)))
        .ForMember(d => d.CardLimit, o => o.MapFrom(s => s.Limit.ToString("C")));
        CreateMap<Card, CreateCardVM>()
        .ForMember(d => d.CardNumber, o => o.MapFrom(s => s.CardNumber.Substring(s.CardNumber.Length - 4)));


        CreateMap<Transaction, TransactionsVM>()
        .ForMember(d => d.Date, o => o.MapFrom(s => s.TransactionDate))
        .ForMember(d => d.Type, o => o.MapFrom(s => ((TransactionTypeEnum)s.TransactionTypeId).ToString()));

        CreateMap<RegisterVM,Customer>()
        .ForMember(d => d.UserName, o => o.MapFrom(s => s.Email));

        CreateMap<UpdateDetailsVM, Customer>()
        .ForAllMembers(o => o.Condition((src, dest, srcMember) => 
        srcMember is not null && 
        (srcMember is not string s || string.IsNullOrWhiteSpace(s))));

        CreateMap<Customer, CustomerDetailsVM>();
    }
}