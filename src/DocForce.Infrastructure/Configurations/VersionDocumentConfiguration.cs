using DocForce.Domain.Entities;
using DocForce.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class VersionDocumentConfiguration : IEntityTypeConfiguration<VersionDocument>
{
    public void Configure(EntityTypeBuilder<VersionDocument> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.DocumentId)
            .IsRequired();

        builder.Property(v => v.Version)
            .IsRequired();

        builder.Property(v => v.Title)
            .IsRequired()
            .HasMaxLength(Constants.DocumentVersionTitleMaxLength);

        builder.Property(v => v.Content)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(v => v.AuthorId)
            .IsRequired();

        builder.Property(v => v.ParentVersionId);

        builder.Property(v => v.ProposalId)
            .IsRequired();

        builder.HasOne(v => v.Document)
            .WithMany(d => d.Versions)
            .HasForeignKey(v => v.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.Author)
            .WithMany(u => u.AuthoredVersions)
            .HasForeignKey(u => u.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.ParentVersion)
            .WithMany(v => v.ChildVersions)
            .HasForeignKey(v => v.ParentVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(v => v.Proposal)
            .WithMany()
            .HasForeignKey(v => v.ProposalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(v => new { v.DocumentId, v.Version })
            .IsUnique();
    }
}
