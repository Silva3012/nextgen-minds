using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Modules.Families.Persistence;
using NextGenMinds.Api.Modules.Insights.Model;
using NextGenMinds.Api.Modules.Insights.Persistence;
using NextGenMinds.Api.Modules.Missions.Model;
using NextGenMinds.Api.Modules.Missions.Persistence;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Persistence;
using NextGenMinds.Api.Modules.Quests.Persistence;
using NextGenMinds.Api.Modules.Quests.Ratings;
using NextGenMinds.Api.Modules.Quests.Requests;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.Api.Shared.Persistence;

/// <summary>The single application DbContext. Modules add their entities and schemas to it.</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser currentUser)
    : IdentityUserContext<Adult, Guid>(options), IDataProtectionKeyContext, ITenantScope
{
    public const string PlatformSchema = "platform";

    public DbSet<Family> Families => Set<Family>();

    public DbSet<Child> Children => Set<Child>();

    public DbSet<QuestRequestRecord> QuestRequests => Set<QuestRequestRecord>();

    public DbSet<StoredQuest> StoredQuests => Set<StoredQuest>();

    public DbSet<QuestRating> QuestRatings => Set<QuestRating>();

    public DbSet<QuestAssignment> QuestAssignments => Set<QuestAssignment>();

    public DbSet<MissionProgress> MissionProgress => Set<MissionProgress>();

    public DbSet<StoredEvidence> Evidence => Set<StoredEvidence>();

    public DbSet<Reflection> Reflections => Set<Reflection>();

    public DbSet<MissionConfirmation> MissionConfirmations => Set<MissionConfirmation>();

    public DbSet<AiCallLog> AiCallLogs => Set<AiCallLog>();

    public DbSet<UsageEvent> UsageEvents => Set<UsageEvent>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <inheritdoc />
    public Guid? CurrentFamilyId => currentUser.FamilyId;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyFamiliesModel();
        builder.ApplyQuestsModel();
        builder.ApplyMissionsModel();
        builder.ApplyPortfolioModel();
        builder.ApplyInsightsModel();
        builder.Entity<DataProtectionKey>().ToTable("DataProtectionKeys", PlatformSchema);

        // Last, so it sees every entity the modules added.
        builder.ApplyTenantQueryFilters(this);
    }
}
