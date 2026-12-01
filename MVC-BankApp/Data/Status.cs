using System.ComponentModel.DataAnnotations;

namespace MVC_BankApp.Data;

public class Status:BaseEntity
{
    [MaxLength(50)]
    public string Name { get; set; }
}