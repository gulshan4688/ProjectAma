using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectAma.core.Entities;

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
        builder.HasIndex(q => q.PlanOrder).IsUnique();
    }
    
}