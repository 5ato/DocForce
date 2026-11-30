using DocForce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class PermissionRoleConfiguration : IEntityTypeConfiguration<PermissionRole>
{
    public void Configure(EntityTypeBuilder<PermissionRole> builder)
    {
        builder.HasKey(pr => pr.Id);

        builder.Property(pr => pr.PermissionId)
            .IsRequired();

        builder.Property(pr => pr.RoleId)
            .IsRequired();

        builder.HasOne(pr => pr.Permission)
            .WithMany(p => p.PermissionRoles)
            .HasForeignKey(pr => pr.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pr => pr.Role)
            .WithMany(r => r.PermissionRoles)
            .HasForeignKey(pr => pr.PermissionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(pr => new { pr.PermissionId, pr.RoleId })
            .IsUnique();
    }
}
