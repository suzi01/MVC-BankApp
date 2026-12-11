using System.ComponentModel.DataAnnotations;
using BankingWeb.Data;
using Microsoft.EntityFrameworkCore;


namespace BankingWeb.Data;

public class Transaction : BaseEntity
{
    [MaxLength(50)]
    public TransactionType TransactionType { get; set; }
    public int TransactionTypeId { get; set; }
    public DateTime TransactionDate { get; set; }
    [MaxLength(150)]
    public string? Description { get; set; }
    public required Card Card { get; set; }
    [Precision(18, 2)]
    public decimal Amount { get; set; }
    public int CardId { get; set; }
    [Precision(18, 2)]
    public decimal BalanceAfter { get; set; }
}