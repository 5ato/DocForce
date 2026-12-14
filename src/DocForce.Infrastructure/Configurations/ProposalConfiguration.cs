using DocForce.Domain.Documents;
using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using DocForce.Share;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedNever();

        builder.Property(p => p.DocumentId)
            .IsRequired();

        builder.Property(p => p.BaseVersionId)
            .IsRequired();

        builder.Property(p => p.AuthorId)
            .IsRequired();

        builder.Property(p => p.Title)
            .IsRequired()
            .HasMaxLength(Constants.DocumentVersionTitleMaxLength);

        builder.Property(p => p.Content)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(p => p.Description)
            .HasColumnType("text");

        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(p => p.ExpiresAt)
            .IsRequired();

        builder.Property(p => p.ClosedAt);

        builder.HasOne<Document>()
            .WithMany()
            .HasForeignKey(p => p.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<VersionDocument>()
            .WithMany()
            .HasForeignKey(p => p.BaseVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(u => u.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.DocumentId, p.Status });

        builder.HasIndex(p => new { p.Status, p.ExpiresAt });

        builder.Navigation(p => p.Votes)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
