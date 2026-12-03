using DocForce.Domain.Entities;
using DocForce.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.HasKey(d => d.Id);

        builder.Property(d => d.OwnerId)
            .IsRequired();

        builder.Property(d => d.CommunityId)
            .IsRequired();

        builder.Property(d => d.Slug)
            .IsRequired()
            .HasMaxLength(Constants.DocumentSlugMaxLength);

        builder.Property(d => d.CurrentVersionId)
            .IsRequired();

        builder.Property(d => d.DeletedAt);

        builder.HasOne(d => d.Owner)
            .WithMany(u => u.OwnedDocuments)
            .HasForeignKey(d => d.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Community)
            .WithMany(c => c.Documents)
            .HasForeignKey(d => d.CommunityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.CurrentVersion)
            .WithMany()
            .HasForeignKey(d => d.CurrentVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => new { d.CommunityId, d.Slug })
            .IsUnique();
    }
}
