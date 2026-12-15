using NextGenMinds.Api.Modules.Missions;
using NextGenMinds.Api.Modules.Portfolio.Model;
using NextGenMinds.Api.Modules.Portfolio.Progress;
using NextGenMinds.Api.Modules.Portfolio.Progress.Badges;
using NextGenMinds.Api.Modules.Quests.Model;

namespace NextGenMinds.UnitTests.Portfolio;

public sealed class BadgeRulesTests
{
    private static readonly Guid _child = Guid.NewGuid();
    private static readonly DateTimeOffset _t0 = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static BadgeSnapshot Snapshot(
        IEnumerable<FinishedMission>? missions = null,
        IEnumerable<FinishedAssignment>? assignments = null,
        IEnumerable<(Guid, string)>? evidence = null,
        IEnumerable<MissionConfirmation>? confirmations = null) =>
        new([.. missions ?? []], [.. assignments ?? []], (evidence ?? []).ToHashSet(), [.. confirmations ?? []]);

    private static FinishedMission Finished(Guid assignment, string key, Pillar pillar, DateTimeOffset at) =>
        new(assignment, _child, Guid.NewGuid(), key, pillar, "Title", "Quest", at);

    private static MissionConfirmation Confirmed(Pillar pillar, DateTimeOffset at) =>
        new() { Id = Guid.NewGuid(), ChildId = _child, AssignmentId = Guid.NewGuid(), MissionKey = "m", Pillar = pillar, ConfirmedAt = at };

    // ---- first-mission ----

    [Fact]
    public void FirstMission_NothingFinished_NoBadge() =>
        Assert.Empty(new FirstMissionRule().Evaluate(Snapshot()));

    [Fact]
    public void FirstMission_SeveralFinished_EarnedAtTheEarliest()
    {
        var a = Guid.NewGuid();
        var snapshot = Snapshot([Finished(a, "b", Pillar.Discover, _t0.AddHours(2)), Finished(a, "a", Pillar.Create, _t0.AddHours(1))]);

        var badge = Assert.Single(new FirstMissionRule().Evaluate(snapshot));

        Assert.Equal("first-mission", badge.Key);
        Assert.Equal(_t0.AddHours(1), badge.EarnedAt);
    }

    [Fact]
    public void FirstMission_ShowMissionAlone_StillCounts()
    {
        var snapshot = Snapshot([Finished(Guid.NewGuid(), "show", Pillar.Show, _t0)]);

        Assert.Single(new FirstMissionRule().Evaluate(snapshot));
    }

    // ---- quest-stamp ----

    [Fact]
    public void QuestStamp_ProjectNotFinished_NoBadge()
    {
        var snapshot = Snapshot(missions: [Finished(Guid.NewGuid(), "a", Pillar.Create, _t0)]);

        Assert.Empty(new QuestStampRule().Evaluate(snapshot));
    }

    [Fact]
    public void QuestStamp_EveryMissionHasEvidence_EarnedWhenTheProjectFinished()
    {
        var id = Guid.NewGuid();
        string[] keys = ["c", "d", "e", "b", "show"];
        var snapshot = Snapshot(
            assignments: [new FinishedAssignment(id, _child, "Robot Football", keys, _t0.AddDays(3))],
            evidence: keys.Select(k => (id, k)));

        var badge = Assert.Single(new QuestStampRule().Evaluate(snapshot));

        Assert.Equal($"quest-stamp-{id:D}", badge.Key);
        Assert.Equal("Robot Football", badge.QuestTitle);
        Assert.Equal(_t0.AddDays(3), badge.EarnedAt);
    }

    [Fact]
    public void QuestStamp_ShowMissionHasNoEvidence_NoBadge()
    {
        var id = Guid.NewGuid();
        string[] keys = ["c", "d", "e", "b", "show"];
        var snapshot = Snapshot(
            assignments: [new FinishedAssignment(id, _child, "Q", keys, _t0)],
            evidence: keys.Where(k => k != "show").Select(k => (id, k)));

        Assert.Empty(new QuestStampRule().Evaluate(snapshot));
    }

    [Fact]
    public void QuestStamp_EvidenceOfAnotherProject_DoesNotCount()
    {
        var id = Guid.NewGuid();
        var snapshot = Snapshot(
            assignments: [new FinishedAssignment(id, _child, "Q", ["a"], _t0)],
            evidence: [(Guid.NewGuid(), "a")]);

        Assert.Empty(new QuestStampRule().Evaluate(snapshot));
    }

    [Fact]
    public void QuestStamp_TwoFinishedProjects_OneBadgeEach()
    {
        var one = Guid.NewGuid();
        var two = Guid.NewGuid();
        var snapshot = Snapshot(
            assignments: [new FinishedAssignment(one, _child, "A", ["x"], _t0), new FinishedAssignment(two, _child, "B", ["x"], _t0.AddDays(1))],
            evidence: [(one, "x"), (two, "x")]);

        Assert.Equal(2, new QuestStampRule().Evaluate(snapshot).Count);
    }

    // ---- pillar-practise ----

    [Fact]
    public void PillarPractise_OneConfirmation_NoBadge() =>
        Assert.Empty(new PillarPractiseRule().Evaluate(Snapshot(confirmations: [Confirmed(Pillar.Create, _t0)])));

    [Fact]
    public void PillarPractise_SecondConfirmation_EarnedAtTheTimeItWasConfirmed()
    {
        var snapshot = Snapshot(confirmations: [
            Confirmed(Pillar.Create, _t0.AddDays(5)),
            Confirmed(Pillar.Create, _t0),
            Confirmed(Pillar.Create, _t0.AddDays(9)),
            Confirmed(Pillar.Build, _t0)]);

        var badge = Assert.Single(new PillarPractiseRule().Evaluate(snapshot));

        Assert.Equal("pillar-practise-create", badge.Key);
        Assert.Equal("Creator: Practise", badge.Title);
        Assert.Equal(Pillar.Create, badge.Pillar);
        Assert.Equal(_t0.AddDays(5), badge.EarnedAt);
    }

    [Fact]
    public void PillarPractise_TwoPillarsReachIt_OneBadgeEach()
    {
        var snapshot = Snapshot(confirmations: [
            Confirmed(Pillar.Discover, _t0), Confirmed(Pillar.Discover, _t0.AddDays(1)),
            Confirmed(Pillar.Build, _t0), Confirmed(Pillar.Build, _t0.AddDays(2))]);

        var titles = new PillarPractiseRule().Evaluate(snapshot).Select(b => b.Title).ToList();

        Assert.Equal(["Discoverer: Practise", "Builder: Practise"], titles);
    }

    // ---- the builder ----

    private static ProgressBuilder Builder() =>
        new([new FirstMissionRule(), new QuestStampRule(), new PillarPractiseRule()]);

    [Fact]
    public void Build_NothingConfirmed_AllFourPillarsAreSparkInFixedOrder()
    {
        var view = Builder().Build(Snapshot());

        Assert.Equal([Pillar.Create, Pillar.Discover, Pillar.Engineer, Pillar.Build], view.Pillars.Select(p => p.Pillar));
        Assert.All(view.Pillars, p =>
        {
            Assert.Equal(PillarLevel.Spark, p.Level);
            Assert.Equal(0, p.ConfirmedCount);
            Assert.Equal(2, p.NextLevelAt);
        });
        Assert.Empty(view.Badges);
    }

    [Fact]
    public void Build_ShowMissionsAndUnconfirmedMissions_DoNotRaiseALevel()
    {
        var a = Guid.NewGuid();
        var view = Builder().Build(Snapshot(missions: [
            Finished(a, "s", Pillar.Show, _t0), Finished(a, "c", Pillar.Create, _t0), Finished(a, "d", Pillar.Discover, _t0)]));

        Assert.All(view.Pillars, p => Assert.Equal(PillarLevel.Spark, p.Level));
    }

    [Fact]
    public void Build_Badges_AreNewestFirst()
    {
        var view = Builder().Build(Snapshot(
            missions: [Finished(Guid.NewGuid(), "c", Pillar.Create, _t0)],
            confirmations: [Confirmed(Pillar.Create, _t0.AddDays(1)), Confirmed(Pillar.Create, _t0.AddDays(2))]));

        Assert.Equal(["pillar-practise-create", "first-mission"], view.Badges.Select(b => b.Key));
        Assert.Equal(PillarLevel.Practise, view.Pillars[0].Level);
        Assert.Equal(5, view.Pillars[0].NextLevelAt);
    }
}
