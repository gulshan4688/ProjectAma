using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectAma.core.Entities;
using ProjectAma.Infrastructure.Identity;

namespace ProjectAma.Infrastructure.Data.Configurations;

// HasOne<AppUser>() without a property: the foreign key exists in SQL,
// but the core entities never have to know about AppUser.

public class QuestionProgressConfiguration : IEntityTypeConfiguration<QuestionProgress>
{
    public void Configure(EntityTypeBuilder<QuestionProgress> builder)
    {
        builder.ToTable("QuestionProgress");
        builder.Ignore(p => p.IsSolved);
        builder.Property(p => p.Pattern).HasMaxLength(120);
        builder.HasIndex(p => new { p.UserId, p.QuestionId }).IsUnique();
        builder.HasIndex(p => new { p.UserId, p.NextRevision });

        builder.HasOne<AppUser>().WithMany().HasForeignKey(p => p.UserId);
        builder.HasOne(p => p.Question).WithMany(q => q.Progress).HasForeignKey(p => p.QuestionId);
    }
}

public class RevisionConfiguration : IEntityTypeConfiguration<Revision>
{
    public void Configure(EntityTypeBuilder<Revision> builder)
    {
        builder.HasIndex(r => new { r.UserId, r.QuestionId, r.RevisedOn }).IsUnique();
        builder.HasIndex(r => new { r.UserId, r.RevisedOn });

        builder.HasOne<AppUser>().WithMany().HasForeignKey(r => r.UserId);
    }
}

public class TopicMarkConfiguration : IEntityTypeConfiguration<TopicMark>
{
    public void Configure(EntityTypeBuilder<TopicMark> builder)
    {
        builder.HasIndex(m => new { m.UserId, m.QuestionId }).IsUnique();

        builder.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId);
        builder.HasOne(m => m.Question).WithMany(q => q.TopicMarks).HasForeignKey(m => m.QuestionId);
    }
}

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettings>
{
    public void Configure(EntityTypeBuilder<UserSettings> builder)
    {
        builder.ToTable("UserSettings");
        builder.HasKey(s => s.UserId);

        // Users from before levels existed keep the interview plan.
        builder.Property(s => s.Level).HasDefaultValue(Level.Interview).HasSentinel((Level)0);
        builder.HasOne<AppUser>().WithOne().HasForeignKey<UserSettings>(s => s.UserId);
    }
}

public class DailyActivityConfiguration : IEntityTypeConfiguration<DailyActivity>
{
    public void Configure(EntityTypeBuilder<DailyActivity> builder)
    {
        builder.ToTable("DailyActivity");
        builder.HasKey(a => new { a.UserId, a.Day });
        builder.HasOne<AppUser>().WithMany().HasForeignKey(a => a.UserId);
    }
}
