using System.ComponentModel.DataAnnotations;
using BankingWeb.Data;

namespace BankingWeb.Data;

public class Status:BaseEntity
{
    [MaxLength(50)]
    public string Name { get; set; }
}