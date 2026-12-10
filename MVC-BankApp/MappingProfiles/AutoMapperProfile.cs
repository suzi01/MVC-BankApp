using AutoMapper;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Account;
using MVC_BankApp.Models.Card;
using MVC_BankApp.Models.Transaction;
using MVC_BankApp.Services.Cards;
using MVC_BankApp.Services.Transactions;

namespace MVC_BankApp.MappingProfiles;

public class AutoMapperProfile:Profile
{
    public AutoMapperProfile()
    {
        CreateMap<Card, CardDetailsVM>()
        .ForMember(d => d.CardBalance, o => o.MapFrom(s => s.Balance.ToString("C")))
        .ForMember(d => d.CardStatus, o => o.MapFrom(s => ((CardStatusEnum)s.StatusTypeId).ToString()))
        .ForMember(d => d.CardNumber, o => o.MapFrom(s => s.CardNumber.Substring(s.CardNumber.Length - 4)));
        CreateMap<Card, CreateCardVM>();


        CreateMap<Transaction, TransactionsVM>()
        .ForMember(d => d.Date, o => o.MapFrom(s => s.TransactionDate))
        .ForMember(d => d.Type, o => o.MapFrom(s => ((TransactionType)s.TransactionTypeId).ToString()));

        CreateMap<RegisterVM,Customer>()
        .ForMember(d => d.UserName, o => o.MapFrom(s => s.Email));
    }
}