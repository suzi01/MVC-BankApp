using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class IdentityCustomerRoleConfiguration : IEntityTypeConfiguration<IdentityUserRole<string>>
{
    public void Configure(EntityTypeBuilder<IdentityUserRole<string>> builder)
    {
        builder.HasData(
            new IdentityUserRole<string>
            {
                RoleId = "db35878c-621d-4034-9c02-e39b0bbc0790",
                UserId = "408aa945-3d84-4421-8342-7269ec64d949"
            });
    }

}