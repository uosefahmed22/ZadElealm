using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZadElealm.Core.Models;

namespace ZadElealm.Repository.Data.Config;

public sealed class CourseQuizDraftConfiguration : IEntityTypeConfiguration<CourseQuizDraft>
{
    public void Configure(EntityTypeBuilder<CourseQuizDraft> builder)
    {
        builder.Property(x => x.Topic).HasMaxLength(80).IsRequired();
        builder.Property(x => x.QuestionsJson).IsRequired();
        builder.HasIndex(x => x.CourseId).IsUnique();
        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(x => x.CourseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
