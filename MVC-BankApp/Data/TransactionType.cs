using System.ComponentModel.DataAnnotations;

namespace MVC_BankApp.Data.Configurations;

public class TransactionType: BaseEntity
{
    [MaxLength(50)]
    public string Type { get; set; }
}