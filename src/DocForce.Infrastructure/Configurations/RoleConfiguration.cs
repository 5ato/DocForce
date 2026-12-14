using DocForce.Domain.Communities;
using DocForce.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id)
            .ValueGeneratedNever();

        builder.Property(r => r.CommunityId)
            .IsRequired();

        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(Constants.RoleNameMaxLength);

        builder.HasMany(r => r.PermissionRoles)
            .WithOne()
            .HasForeignKey(r => r.RoleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(r => new { r.CommunityId, r.Name })
            .IsUnique();

        builder.Navigation(r => r.PermissionRoles)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
