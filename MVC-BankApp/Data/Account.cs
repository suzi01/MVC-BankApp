namespace MVC_BankApp.Data;

public class Account : BaseEntity
{
    public List<Card>? Cards { get; set; }
    public Guid UserId { get; set; }
    public Status StatusType {get; set;}
    public DateTime CreatedAt {get; set;}
}