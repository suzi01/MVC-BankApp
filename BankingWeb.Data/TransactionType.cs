using System.ComponentModel.DataAnnotations;
using BankingWeb.Data;

namespace BankingWeb.Data;

public class TransactionType: BaseEntity
{
    [MaxLength(50)]
    public string Type { get; set; }
}