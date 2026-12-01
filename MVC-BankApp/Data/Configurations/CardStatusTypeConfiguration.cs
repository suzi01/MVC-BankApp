using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class CardStatusTypeConfiguration : IEntityTypeConfiguration<Status>
{
    public void Configure(EntityTypeBuilder<Status> builder)
    {
        builder.HasData(new Status
        {
            Id = 1,
            Name = "Active"
        },
        new Status
        {
            Id = 2,
            Name = "Inactive"
        });
    }
}
