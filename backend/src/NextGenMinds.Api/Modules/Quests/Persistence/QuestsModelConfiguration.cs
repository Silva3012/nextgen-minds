using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Quests.Requests;

namespace NextGenMinds.Api.Modules.Quests.Persistence;

public static class QuestsModelConfiguration
{
    /// <summary>The unique index that stops one child copying the same library Quest twice.</summary>
    public const string LibraryCopyIndexName = "IX_Quests_ChildId_LibrarySourceQuestId";

    public const string Schema = "quests";

    public static ModelBuilder ApplyQuestsModel(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<QuestRequestRecord>(request =>
        {
            request.ToTable("QuestRequests", Schema);
            request.HasKey(r => r.Id);
            request.Property(r => r.Interests).HasColumnType("text[]");
            request.Property(r => r.NoticedText).HasMaxLength(QuestRequestBounds.MaxNoticedLength);
            request.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            request.Property(r => r.FailureCode).HasMaxLength(60);
            // The daily limit counts a child's requests since midnight; the requeue on start looks up unfinished ones.
            request.HasIndex(r => new { r.ChildId, r.CreatedAt });
            request.HasIndex(r => r.Status);
        });

        modelBuilder.Entity<StoredQuest>(quest =>
        {
            quest.ToTable("Quests", Schema);
            quest.HasKey(q => q.Id);
            quest.Property(q => q.Status).HasConversion<string>().HasMaxLength(20);
            quest.Property(q => q.AgeBand).HasMaxLength(10).IsRequired();
            quest.Property(q => q.Interests).HasColumnType("text[]");
            quest.Property(q => q.Content).HasColumnType("jsonb").IsRequired();
            quest.HasOne<QuestRequestRecord>().WithMany().HasForeignKey(q => q.QuestRequestId).IsRequired();
            quest.HasIndex(q => q.QuestRequestId).IsUnique();
            quest.HasIndex(q => new { q.FamilyId, q.ChildId });
            // The parent's inbox: one family's Quests in a status.
            quest.HasIndex(q => new { q.FamilyId, q.Status });
            // The library looks across families for approved originals.
            quest.HasIndex(q => q.Status);
            // A child can copy a library Quest once; two taps at once cannot make two copies.
            quest.HasIndex(q => new { q.ChildId, q.LibrarySourceQuestId })
                .HasDatabaseName(LibraryCopyIndexName)
                .IsUnique()
                .HasFilter("\"LibrarySourceQuestId\" IS NOT NULL");
        });

        return modelBuilder;
    }
}
