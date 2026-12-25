# Library seed

Approved Quests that are in the Quest library from day one, so the first families are offered good projects and not
only brand-new AI ones.

**In the library now** (eval run 2026-12-20, `claude-haiku-5-5`, generator v3, safety review v2):

| File | Quest | Interests | Sessions |
| --- | --- | --- | --- |
| `dinosaurs.json` | Dinosaur Dig Lab | dinosaurs | 4 x 30 min |
| `football-music.json` | Goal Beat Makers | football, music | 6 x 45 min |
| `space-robots.json` | Space Robot Quest | space, robots | 5 x 40 min |

Only an eval request whose interests are keys from the fixed list (see "File format") can become a seed file. Most requests in
`backend/evals/quest-set/requests.json` use free words ("baking cakes", "my dog"), so their Quests are refused here.

## How a Quest gets in

1. Run the eval runner (`dotnet run --project backend/evals/NextGenMinds.Evals`). Each Quest that passed the schema, the Quest
   rules and the **safety review** is written to `backend/evals/reports/<run>/quests/<id>.json`, next to the readable `<id>.md`.
2. Ntsika reads the `.md`, picks the Quests that are good enough for a child, and copies the matching `.json` files **as they are**
   into this folder. Do not edit them: the Quest text is exactly what the safety review saw.
3. **Committing the file is the adult approval** (domain rule 4). It goes through a pull request like any change, so it is on record
   who approved what and when.
4. On the next deploy, the API loads the files at start (`LibrarySeed:Enabled` is on in staging and production).

A family that uses a library Quest still gets its own copy as a Draft and still needs **its own parent's approval**. (Decision: [D-034](../../docs/decisions/D-034-seeded-library-quests.md).)

## File format

One Quest per file, any file name ending in `.json`:

```json
{
  "interests": ["football", "music"],
  "sessions": 6,
  "minutesPerSession": 45,
  "ageBand": "9-12",
  "source": { "evalRequestId": "football-music", "model": "claude-haiku-5-5", "generatedAtUtc": "2026-12-20T10:00:00+00:00" },
  "quest": { "schemaVersion": 2, "title": "...", "...": "the Quest JSON exactly as generated" }
}
```

| Field | Meaning |
| --- | --- |
| `interests` | The interest **keys** (for example `football`, not "Football") the library matches on: one to three, from the fixed list. A child sees the Quest when every one of these is among their picks. |
| `sessions`, `minutesPerSession` | What the Quest was made for. A child must ask for the same. |
| `ageBand` | `9-12`. |
| `quest` | The Quest, schema version 2. |
| `source` | Optional note about where it came from. Not used for matching. |

## What the API checks before storing a file

The same bar as a generated Quest: the schema, every Quest rule (`QuestValidator`), the request-fidelity check (the Quest has the
interests, sessions and minutes the file says) and the rules for a child's request on the facts above.
A file that fails is **logged as an error with the reasons and skipped**. The API still starts, and the other files are still loaded.
Search the logs for `Library seed file`.

## Things to know

- Loading is **safe to repeat**. A Quest's id is a hash of its content, so a file already loaded is not added again, and two files
  with the same Quest are one entry. To fix a Quest, add a corrected file; to replace it, ask an engineer to retire the old one,
  because deleting a file here does not remove a Quest that is already loaded.
- Seeded Quests belong to a system "library" family that has no adult and no child, so nobody can sign in as it and no family ever sees
  it in a list. Only the library's own search reads them. See the S5.3 write-up.
- Rated at or below 2 stars on average, a seeded Quest is hidden like any other library Quest.
