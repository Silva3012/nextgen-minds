# Eval reports

Each run of `NextGenMinds.Evals` writes a folder here: `<yyyyMMdd-HHmmss>-<model>/`, with `summary.md`,
`summary.json`, and in `quests/` one Markdown file per Quest and, for each Quest that passed, a library seed file (`<id>.json`, see `backend/library-seed/README.md`).

Reports are not committed by default (`.gitignore`). To keep one on purpose, for example the run that is the
M0 evidence, add it by force:

```powershell
git add -f backend/evals/reports/<folder>
```
