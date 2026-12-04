using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class IdentityRoleConfiguration :IEntityTypeConfiguration<IdentityRole>
{
    public void Configure(EntityTypeBuilder<IdentityRole> builder)
    {
        // IdentityRole generates ConcurrencyStamp with Guid.NewGuid(), so the stamps are fixed to keep the seed stable.
        builder.HasData(
            new IdentityRole
            {
                Id = "e3069b54-6f9f-45c5-93e1-7e638e62078c", 
                Name = "Admin", 
                NormalizedName = "ADMIN",
                ConcurrencyStamp = "475315e9-b556-480c-acc8-59824233b1df"
            },
            new IdentityRole
            {
                Id = "db35878c-621d-4034-9c02-e39b0bbc0790", 
                Name = "User", 
                NormalizedName = "USER",
                ConcurrencyStamp = "fe586957-0af6-48f9-9b1e-e8fbacd7ae09"
            });
    }
}