# D-017 — Shared Result shape

**Status:** Accepted · **Date:** 2026-12-04 · **Raised by:** Reviewer · **Raised in:** S0.2
**Context:** `CLAUDE.md` says expected failures return a `Result<T>` but doesn't fix its shape. S0.2 adds the first shared one, and every module will copy it, so it should be written down before S1.x endpoints start mapping it to HTTP.
**Options:**
- a) `Result<TValue, TError>` in `Shared/Outcomes`: the error type is chosen per use (e.g. `IReadOnlyList<QuestValidationError>`). Precise and no shared error base class; slightly longer type names.
- b) `Result<T>` with one shared `Error(Code, Message)` record (or a list of them). Shorter; every module maps its errors into one generic shape, losing paths and other detail unless `Error` grows.
**Recommendation:** a). It is what S0.2 shipped and keeps validation errors (code, message, path) typed. Namespace `Shared.Outcomes`, because `Shared.Results` hides ASP.NET Core's `Results`. The static `Success`/`Failure` factories keep a local `#pragma warning disable CA1000` with a comment. Endpoints map `TError` to `Results.Problem` / `Results.ValidationProblem`.
**Decision:** a) (Ntsika, 2026-12-09, with the M1 plan).
**Consequences:** `CLAUDE.md`'s `Result<T>` wording is read as this type; later modules reuse it rather than adding their own.

[All decisions](README.md)
