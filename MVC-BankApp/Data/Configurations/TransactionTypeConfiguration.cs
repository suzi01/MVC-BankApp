using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class TransactionTypeConfiguration: IEntityTypeConfiguration<TransactionType>
{
    public void Configure(EntityTypeBuilder<TransactionType> builder)
    {
        builder.HasData(new TransactionType
        {
            Id = 1,
            Type = "Deposit",
        },
        new TransactionType{    
            Id = 2,
            Type = "Withdrawal",
        },
        new TransactionType{    
            Id = 3,
            Type = "TransferIn",
        },
        new TransactionType{    
            Id = 4,
            Type = "TransferOut",
        });
    }
}