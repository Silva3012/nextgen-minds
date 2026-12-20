using System.Text.Json;
using NextGenMinds.Api.Modules.Families.Privacy;
using NextGenMinds.Api.Shared.Privacy;

namespace NextGenMinds.UnitTests.Families.Privacy;

public sealed class FamilyExportCollectorTests
{
    private static readonly DateTimeOffset _at = new(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);

    private static ExportChild Child(string name, int day) =>
        new(Guid.NewGuid(), name, "fox", "9-12", new DateTimeOffset(2026, 12, day, 8, 0, 0, TimeSpan.Zero));

    private static JsonElement Parse(FamilyExportCollector collector) => JsonElement.Parse(collector.ToJson(_at));

    [Fact]
    public void ToJson_Empty_HasVersionTimeChildrenAndMissingFiles()
    {
        var root = Parse(new FamilyExportCollector());

        Assert.Equal(1, root.GetProperty("exportVersion").GetInt32());
        Assert.Equal(_at, root.GetProperty("exportedAt").GetDateTimeOffset());
        Assert.Equal(0, root.GetProperty("children").GetArrayLength());
        Assert.Equal(0, root.GetProperty("missingFiles").GetArrayLength());
    }

    [Fact]
    public void ToJson_ChildSections_AreNestedUnderThatChildOnly()
    {
        var collector = new FamilyExportCollector();
        var first = Child("Sipho", 1);
        var second = Child("Zoe", 2);
        collector.AddChild(second);
        collector.AddChild(first);
        collector.AddChildSection(first.Id, "quests", new[] { new { Title = "Juice lab" } });

        var children = Parse(collector).GetProperty("children");

        Assert.Equal(["Sipho", "Zoe"], children.EnumerateArray().Select(c => c.GetProperty("displayName").GetString()));
        Assert.Equal("Juice lab", children[0].GetProperty("quests")[0].GetProperty("title").GetString());
        Assert.False(children[1].TryGetProperty("quests", out _));
    }

    [Fact]
    public void ToJson_ChildProfile_HasOnlyTheProfileFields()
    {
        var collector = new FamilyExportCollector();
        collector.AddChild(Child("Sipho", 1));

        var names = Parse(collector).GetProperty("children")[0].EnumerateObject().Select(p => p.Name);

        Assert.Equal(["id", "displayName", "avatar", "ageBand", "createdAt"], names);
    }

    [Fact]
    public void ToJson_FamilySectionsAndEnums_AreCamelCaseAndText()
    {
        var collector = new FamilyExportCollector();
        collector.AddSection("ratings", new[] { new { Stars = 5, Status = DayOfWeek.Monday } });

        var rating = Parse(collector).GetProperty("ratings")[0];

        Assert.Equal(5, rating.GetProperty("stars").GetInt32());
        Assert.Equal("Monday", rating.GetProperty("status").GetString());
    }

    [Fact]
    public void ToJson_MissingFiles_AreListedSorted()
    {
        var collector = new FamilyExportCollector();
        collector.ReportMissingFile("evidence/b.jpg");
        collector.ReportMissingFile("evidence/a.jpg");

        var missing = Parse(collector).GetProperty("missingFiles");

        Assert.Equal(["evidence/a.jpg", "evidence/b.jpg"], missing.EnumerateArray().Select(m => m.GetString()));
    }

    [Fact]
    public void AddSection_SameNameTwice_Throws()
    {
        var collector = new FamilyExportCollector();
        collector.AddSection("ratings", new object());

        Assert.Throws<InvalidOperationException>(() => collector.AddSection("ratings", new object()));
    }

    [Fact]
    public void AddChildSection_ForAChildNobodyAdded_IsLeftOutAndCounted()
    {
        var collector = new FamilyExportCollector();

        collector.AddChildSection(Guid.NewGuid(), "quests", new object());

        Assert.Equal(0, Parse(collector).GetProperty("children").GetArrayLength());
        Assert.Equal(1, collector.UnlistedChildSectionCount);
    }

    [Fact]
    public void ToJson_ChildSectionAddedBeforeTheChild_IsKept()
    {
        var collector = new FamilyExportCollector();
        var child = Child("Sipho", 1);
        collector.AddChildSection(child.Id, "quests", new[] { new { Title = "Juice lab" } });
        collector.AddChild(child);

        var entry = Parse(collector).GetProperty("children")[0];

        Assert.Equal("Juice lab", entry.GetProperty("quests")[0].GetProperty("title").GetString());
        Assert.Equal(0, collector.UnlistedChildSectionCount);
    }

    [Fact]
    public void AddChildSection_SameNameTwiceBeforeTheChild_Throws()
    {
        var collector = new FamilyExportCollector();
        var childId = Guid.NewGuid();
        collector.AddChildSection(childId, "quests", new object());

        Assert.Throws<InvalidOperationException>(() => collector.AddChildSection(childId, "quests", new object()));
    }

    [Fact]
    public void AddChild_SameChildTwice_Throws()
    {
        var collector = new FamilyExportCollector();
        var child = Child("Sipho", 1);
        collector.AddChild(child);

        Assert.Throws<InvalidOperationException>(() => collector.AddChild(child));
    }
}
