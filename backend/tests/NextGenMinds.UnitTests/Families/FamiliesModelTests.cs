using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using NextGenMinds.Api.Modules.Families.Model;
using NextGenMinds.Api.Shared.Persistence;
using NextGenMinds.Api.Shared.Tenancy;

namespace NextGenMinds.UnitTests.Families;

public sealed class FamiliesModelTests
{
    private static IModel BuildModel()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=unused")
            .Options;
        using var db = new AppDbContext(options, new NobodySignedIn());
        return db.GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void Model_Adult_IsNotTenantFiltered()
    {
        var adult = BuildModel().FindEntityType(typeof(Adult))!;

        Assert.Empty(adult.GetDeclaredQueryFilters());
    }

    [Fact]
    public void Model_Adult_HasUniqueEmailIndexInFamiliesSchema()
    {
        var adult = BuildModel().FindEntityType(typeof(Adult))!;

        Assert.Equal("families", adult.GetSchema());
        Assert.Contains(adult.GetIndexes(), index =>
            index.IsUnique && index.Properties.Single().Name == nameof(Adult.NormalizedEmail));
    }

    [Fact]
    public void Model_DataProtectionKeys_LiveInPlatformSchema()
    {
        var keys = BuildModel().GetEntityTypes().Single(type => type.ClrType.Name == "DataProtectionKey");

        Assert.Equal("platform", keys.GetSchema());
    }

    private sealed class NobodySignedIn : ICurrentUser
    {
        public Guid? AdultId => null;

        public Guid? FamilyId => null;

        public Guid? ChildId => null;
    }
}
