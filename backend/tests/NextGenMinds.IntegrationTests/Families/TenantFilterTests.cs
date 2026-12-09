using Microsoft.EntityFrameworkCore;
using NextGenMinds.Api.Shared.Tenancy;
using Testcontainers.PostgreSql;

namespace NextGenMinds.IntegrationTests.Families;

public sealed class TenantFilterTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();
    private readonly Guid _familyA = Guid.NewGuid();
    private readonly Guid _familyB = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var seed = CreateContext(null);
        await seed.Database.EnsureCreatedAsync();
        seed.Notes.AddRange(
            new TenantNote { Id = Guid.NewGuid(), FamilyId = _familyA, Text = "a" },
            new TenantNote { Id = Guid.NewGuid(), FamilyId = _familyB, Text = "b" });
        await seed.SaveChangesAsync();
    }

    public Task DisposeAsync() => _postgres.DisposeAsync().AsTask();

    [Fact]
    public async Task Query_FamilyASignedIn_SeesOnlyFamilyARows()
    {
        await using var db = CreateContext(_familyA);

        var notes = await db.Notes.AsNoTracking().ToListAsync(CancellationToken.None);

        Assert.Equal(["a"], notes.Select(n => n.Text));
    }

    [Fact]
    public async Task Query_FamilyBSignedIn_SeesOnlyFamilyBRows()
    {
        await using var db = CreateContext(_familyB);

        var notes = await db.Notes.AsNoTracking().ToListAsync(CancellationToken.None);

        Assert.Equal(["b"], notes.Select(n => n.Text));
    }

    [Fact]
    public async Task Query_NobodySignedIn_SeesNothing()
    {
        await using var db = CreateContext(null);

        var notes = await db.Notes.AsNoTracking().ToListAsync(CancellationToken.None);

        Assert.Empty(notes);
    }

    [Fact]
    public async Task Query_IgnoreQueryFilters_SeesEveryFamily()
    {
        await using var db = CreateContext(_familyA);

        var count = await db.Notes.IgnoreQueryFilters().CountAsync(CancellationToken.None);

        Assert.Equal(2, count);
    }

    private TenantTestDbContext CreateContext(Guid? familyId) =>
        new(new DbContextOptionsBuilder<TenantTestDbContext>().UseNpgsql(_postgres.GetConnectionString()).Options, familyId);

    private sealed class TenantTestDbContext(DbContextOptions<TenantTestDbContext> options, Guid? familyId)
        : DbContext(options), ITenantScope
    {
        public DbSet<TenantNote> Notes => Set<TenantNote>();

        public Guid? CurrentFamilyId => familyId;

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.ApplyTenantQueryFilters(this);
    }

    private sealed class TenantNote : ITenantOwned
    {
        public Guid Id { get; init; }

        public Guid FamilyId { get; init; }

        public string Text { get; init; } = string.Empty;
    }
}
