# D-029 — Skill levels and badges

**Status:** Accepted · **Date:** 2026-12-15 · **Raised by:** Orchestrator · **Raised in:** S4.2
**Context:** The plan asks for skill levels (Spark → Practise → Strong → Expert) linked to evidence and confirmed by an adult, plus badge rules including a Quest stamp. Quests tag missions with free-text skills from the AI (`fair-testing`, …), which are not a stable list. Screens 3 and 8 show one level per pillar.
**Options:**
- a) One level per **pillar** (Create, Discover, Engineer, Build), raised by missions a parent has confirmed. Stable, matches the designs, four rows to explain to a child.
- b) One level per AI skill tag. Richer, but tags are unbounded and inconsistent between Quests ("fair-testing" vs "fair-test"); would need a curated skill list first.
**Recommendation:** a.
**Decision:** a (Ntsika approved the M4 plan card "Go as planned", 2026-12-15). Details:
- A parent **confirms** a finished mission (after looking at its photo or voice note). Show missions do not count toward a pillar.
- Level from confirmed missions in that pillar: 0–1 **Spark**, 2–4 **Practise**, 5–9 **Strong**, 10+ **Expert**. (Roughly one mission per pillar per Quest, so Practise after ~2 Quests, Expert after ~10.) Thresholds live in one place in code.
- **Badges are derived, not stored**: each badge is an `IBadgeRule` that reads a snapshot (finished missions, finished projects, confirmations) and returns awarded badges with the time of the fact that earned them. No award table, no events between modules, and a new rule is a new class. Starting rules: first mission finished; Quest stamp per finished project (every mission, all four pillars and Show, has evidence); one badge per pillar reaching Practise.
- Badges that need someone to judge the work (e.g. "First Profit", "Fair Tester" on screen 8) are out for now.
**Consequences:** New `portfolio.MissionConfirmations` table. Missions exposes a read-only public interface for finished missions; Portfolio computes levels and badges. A "new badge!" moment would need stored seen-state later.

[All decisions](README.md)
