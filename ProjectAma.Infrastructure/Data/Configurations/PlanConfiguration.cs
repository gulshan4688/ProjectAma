using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectAma.core.Entities;

namespace ProjectAma.Infrastructure.Data.Configurations;

public class PlanItemConfiguration : IEntityTypeConfiguration<PlanItem>
{
    public void Configure(EntityTypeBuilder<PlanItem> builder)
    {
        // One question at each position, and no question twice in one plan.
        builder.HasIndex(i => new { i.Level, i.Position }).IsUnique();
        builder.HasIndex(i => new { i.QuestionId, i.Level }).IsUnique();
    }
}

public class PracticeProblemConfiguration : IEntityTypeConfiguration<PracticeProblem>
{
    public void Configure(EntityTypeBuilder<PracticeProblem> builder)
    {
        builder.HasKey(p => p.QuestionId);
        builder.HasOne<Question>().WithOne(q => q.Practice).HasForeignKey<PracticeProblem>(p => p.QuestionId);

        // The examples are always read together with the text, so they are one JSON column.
        builder.OwnsMany(p => p.Examples, examples => examples.ToJson());
    }
}
