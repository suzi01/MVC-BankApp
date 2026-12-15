using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace BankingWeb.Data;

public class Card : BaseEntity
{
    [StringLength(9)]
    [Required]
    public string AccountNumber { get; set; }

    [StringLength(16)]
    [Required]
    public string CardNumber { get; set; }
    public string PinNumber { get; set; } = string.Empty;
    public DateTime CreatedDateTime { get; set; }
    public Status StatusType { get; set; }

    public int StatusTypeId { get; set; }

    [Precision(18, 2)]
    public decimal Balance { get; set; }
    [Precision(18, 2)]
    public decimal Limit { get; set; } = 100M;

    public bool IsBlocked { get; set; } = false;
    public string UserId { get; set; }
    public Customer User { get; set; }
    [Required]
    public int AccountId { get; set; }
    public Account Account { get; set; }
}

