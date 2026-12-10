using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.Model;

namespace NextGenMinds.Api.Modules.Families.Persistence;

public static class FamiliesModelConfiguration
{
    public const string Schema = "families";

    public static ModelBuilder ApplyFamiliesModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Family>(family =>
        {
            family.ToTable("Families", Schema);
            family.HasKey(f => f.Id);
        });

        modelBuilder.Entity<Adult>(adult =>
        {
            adult.ToTable("Adults", Schema);
            adult.Property(a => a.DisplayName).HasMaxLength(80).IsRequired();
            adult.Property(a => a.ConsentVersion).HasMaxLength(40).IsRequired();
            adult.HasOne<Family>().WithMany().HasForeignKey(a => a.FamilyId).IsRequired();
            adult.HasIndex(a => a.FamilyId);
            // One account per email (Identity's own index on NormalizedUserName is unique already).
            adult.HasIndex(a => a.NormalizedEmail).IsUnique();
        });

        modelBuilder.Entity<Child>(child =>
        {
            child.ToTable("Children", Schema);
            child.HasKey(c => c.Id);
            child.Property(c => c.DisplayName).HasMaxLength(30).IsRequired();
            child.Property(c => c.NormalizedDisplayName).HasMaxLength(30).IsRequired();
            child.Property(c => c.Avatar).HasMaxLength(20).IsRequired();
            child.Property(c => c.AgeBand).HasMaxLength(10).IsRequired();
            child.Property(c => c.PinHash).HasMaxLength(200).IsRequired();
            child.HasOne<Family>().WithMany().HasForeignKey(c => c.FamilyId).IsRequired();
            child.HasIndex(c => new { c.FamilyId, c.NormalizedDisplayName }).IsUnique();
        });

        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("AdultClaims", Schema);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("AdultLogins", Schema);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("AdultTokens", Schema);

        return modelBuilder;
    }
}
