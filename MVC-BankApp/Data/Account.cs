namespace MVC_BankApp.Data;

public class Account : BaseEntity
{
    public List<Card>? Cards { get; set; }
    public string UserId { get; set; }
    public Status StatusType {get; set;}
    public int StatusTypeId { get; set; }
    public DateTime CreatedAt {get; set;}

    public Customer User { get; set; }


}