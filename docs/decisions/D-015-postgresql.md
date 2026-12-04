# D-015 — Database is PostgreSQL

**Status:** Accepted · **Date:** 2026-12-04 · **Raised by:** Ntsika · **Supersedes:** the SQL Server part of D-009 and Azure SQL in the stack
**Decision:** The database is PostgreSQL 17. The API uses EF Core 10 with the Npgsql provider
(`Npgsql.EntityFrameworkCore.PostgreSQL`). Local dev: `docker-compose.yaml` runs `postgres:17` and Azurite.
Integration tests use Testcontainers (`Testcontainers.PostgreSql`). Azure: Azure Database for PostgreSQL Flexible Server (Burstable tier for staging).
One `DbContext` with one schema per module (`families`, `quests`, …) is unchanged; PostgreSQL supports schemas natively.
**Consequences:** No vendor lock-in to SQL Server and a cheaper local image. Flexible Server has no serverless auto-pause like
Azure SQL serverless, so staging pays for a small always-on server (it can be stopped by hand). Raw SQL, if ever needed,
is PostgreSQL dialect; still only through parameterised `FromSql`. The NuGet packages are added in S0.1 when the code is written.

[All decisions](README.md)
