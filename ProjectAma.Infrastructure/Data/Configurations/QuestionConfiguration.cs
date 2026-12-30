using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Identity;

namespace ProjectAma.Infrastructure.Data.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.Property(q => q.Title).HasMaxLength(200);
        builder.Property(q => q.Url).HasMaxLength(500);
        builder.Property(q => q.AlternateUrl).HasMaxLength(500);
        builder.Property(q => q.ExternalId).HasMaxLength(100);

        builder.HasIndex(q => q.ExternalId).IsUnique();

        // NoAction: SQL Server allows only one cascade path from a user to a progress row.
        // AccountDataService deletes a user's own questions before the user.
        builder.HasOne<AppUser>().WithMany().HasForeignKey(q => q.OwnerId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
