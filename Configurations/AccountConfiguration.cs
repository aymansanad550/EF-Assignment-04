using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NationalBank.Entities;

namespace NationalBank.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasKey(a => a.AccountNumber);

        builder.Property(a => a.AccountNumber).HasMaxLength(20);
        builder.Property(a => a.CurrentBalance).IsRequired().HasPrecision(18, 2);
        builder.Property(a => a.AccountType).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(a => a.OpeningDate).IsRequired();
        builder.Property(a => a.BranchCode).IsRequired().HasMaxLength(10);

        builder.HasMany(a => a.Transactions)
            .WithOne(t => t.Account)
            .HasForeignKey(t => t.AccountNumber)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
