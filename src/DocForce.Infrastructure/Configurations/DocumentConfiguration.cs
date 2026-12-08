using DocForce.Domain.Communities;
using DocForce.Domain.Documents;
using DocForce.Domain.Users;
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

        builder.Property(d => d.CurrentVersionId);

        builder.Property(d => d.CurrentVersionNumber)
            .IsRequired();

        builder.Property(d => d.DeletedAt);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Community>()
            .WithMany()
            .HasForeignKey(d => d.CommunityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(d => d.Versions)
            .WithOne()
            .HasForeignKey(d => d.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<VersionDocument>()
            .WithMany()
            .HasForeignKey(d => d.CurrentVersionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(d => new { d.CommunityId, d.Slug })
            .IsUnique();

        builder.Navigation(d => d.Versions)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
