using Microsoft.EntityFrameworkCore;

namespace MVC_BankApp.Data;

public class Card : BaseEntity
{
    public string AccountNumber { get; set; }
    public string CardNumber { get; set; }
    public string PinNumber { get; set; }
    public DateTime CreatedDateTime { get; set; }
    public Status StatusType { get; set; }

    public int StatusTypeId { get; set; }

    [Precision(18, 2)]
    public decimal Balance { get; set; }
    [Precision(18, 2)]
    public decimal? Limit { get; set; }
    public Customer User { get; set; }
    public string ApplicationUserId { get; set; }
}

