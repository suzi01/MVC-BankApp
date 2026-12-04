using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasData(new Customer
        {
            Id = "408aa945-3d84-4421-8342-7269ec64d949",
            Email = "user1@localhost.com",
            NormalizedEmail = "USER1@LOCALHOST.COM",
            NormalizedUserName = "USER1@LOCALHOST.COM",
            UserName = "user1@localhost.com",
            // IdentityUser generates these with Guid.NewGuid() in its constructor, so they must be fixed here or the seed changes on every build.
            ConcurrencyStamp = "75516df1-0e90-4922-955c-83134e02f884",
            SecurityStamp = "b4722161-8dcc-4541-a573-0639fd292ec4",
            // Precomputed Identity hash for "P@ssword1". Hashing at build time changes the seed on every build.
            PasswordHash = "AQAAAAIAAYagAAAAENRlaLlZBPb6P6bNcVT9ABPgmiFAKSb9bHzdnrU3G3PJMi1uOhQse4rGnmKSyXTXNQ==",
            EmailConfirmed = true,
            FirstName = "James",
            LastName = "Brown",
            DateOfBirth = new DateOnly(1950, 12, 01),
            Address1 = "Beagel street",
            Address2 = "",
            City = "London",
            Postcode = "LND 23P"
        });
    }
}