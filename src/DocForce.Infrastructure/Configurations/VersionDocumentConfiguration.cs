using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using DocForce.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class VersionDocumentConfiguration : IEntityTypeConfiguration<VersionDocument>
{
    public void Configure(EntityTypeBuilder<VersionDocument> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Id)
            .ValueGeneratedNever();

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

        builder.Property(v => v.ProposalId);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(u => u.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<VersionDocument>()
            .WithMany()
            .HasForeignKey(v => v.ParentVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Proposal>()
            .WithMany()
            .HasForeignKey(v => v.ProposalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(v => new { v.DocumentId, v.Version })
            .IsUnique();
    }
}
