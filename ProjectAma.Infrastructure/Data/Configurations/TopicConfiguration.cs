using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Identity;

namespace ProjectAma.Infrastructure.Data.Configurations;

public class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.Property(t => t.Name).HasMaxLength(50);

        // Two users may each have a "Hashing" topic. HasFilter(null) keeps the rule for
        // built-in topics too, where OwnerId is NULL.
        builder.HasIndex(t => new { t.OwnerId, t.Name }).IsUnique().HasFilter(null);

        builder.HasOne<AppUser>().WithMany().HasForeignKey(t => t.OwnerId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
