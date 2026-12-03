using DocForce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocForce.Infrastructure.Configurations;

public class ProposalVoteConfiguration : IEntityTypeConfiguration<ProposalVote>
{
    public void Configure(EntityTypeBuilder<ProposalVote> builder)
    {
        builder.HasKey(pv => pv.Id);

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

        builder.HasOne(pv => pv.Proposal)
            .WithMany(p => p.Votes)
            .HasForeignKey(pv => pv.ProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(pv => pv.User)
            .WithMany(u => u.Votes)
            .HasForeignKey(pv => pv.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(pv => new { pv.ProposalId, pv.UserId })
            .IsUnique();

        builder.HasIndex(pv => new { pv.UserId, pv.Decision });
    }
}
