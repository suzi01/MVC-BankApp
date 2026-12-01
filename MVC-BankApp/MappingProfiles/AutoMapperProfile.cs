using AutoMapper;
using MVC_BankApp.Data;
using MVC_BankApp.Models.Card;

namespace MVC_BankApp.MappingProfiles;

public class AutoMapperProfile:Profile
{
    public AutoMapperProfile()
    {
        CreateMap<Card, CardDetailsVM>();
    }
}