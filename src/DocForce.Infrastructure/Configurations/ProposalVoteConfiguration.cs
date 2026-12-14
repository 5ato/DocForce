using DocForce.Domain.Proposals;
using DocForce.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class ProposalVoteConfiguration : IEntityTypeConfiguration<ProposalVote>
{
    public void Configure(EntityTypeBuilder<ProposalVote> builder)
    {
        builder.HasKey(pv => pv.Id);

        builder.Property(pv => pv.Id)
            .ValueGeneratedNever();

        builder.Property(pv => pv.ProposalId)
            .IsRequired();

        builder.Property(pv => pv.UserId)
            .IsRequired();

        builder.Property(pv => pv.Decision)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(pv => pv.Comment)
            .HasColumnType("text");

        builder.Property(pv => pv.DecidedAt);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(pv => pv.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(pv => new { pv.ProposalId, pv.UserId })
            .IsUnique();

        builder.HasIndex(pv => new { pv.UserId, pv.Decision });
    }
}
