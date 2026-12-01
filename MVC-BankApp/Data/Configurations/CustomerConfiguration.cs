using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MVC_BankApp.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        var hasher = new PasswordHasher<Customer>();
        builder.HasData(new Customer
        {
            Id = "408aa945-3d84-4421-8342-7269ec64d949",
            Email = "user1@localhost.com",
            NormalizedEmail = "USER1@LOCALHOST.COM",
            NormalizedUserName = "USER1@LOCALHOST.COM",
            UserName = "user1@localhost.com",
            PasswordHash = hasher.HashPassword(null, "P@ssword1"),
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