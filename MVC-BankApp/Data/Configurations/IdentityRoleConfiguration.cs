using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class IdentityRoleConfiguration :IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        builder.HasData(
            new IdentityRole
            {
                Id = "e3069b54-6f9f-45c5-93e1-7e638e62078c", 
                Name = "Admin", 
                NormalizedName = "ADMIN"
            },
            new IdentityRole
            {
                Id = "db35878c-621d-4034-9c02-e39b0bbc0790", 
                Name = "User", 
                NormalizedName = "USER"
            });
    }
}