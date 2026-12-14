---
name: evidence-qa
description: S3.2 evidence QA notes: coverage map, fresh-Azurite check, CI Azurite risk
metadata:
  type: project
---

- Backend coverage lives in Portfolio/EvidenceEndpointTests.cs (main) plus EvidenceHardeningTests.cs (QA: read SAS cannot write, ids-only blob names, concurrent confirm, reflection tenancy, 1-byte-over limits). EvidenceClient helper does request/PUT/confirm; the fixture clock is frozen, so call CatchUpWithSystemClock before asking for a SAS.
- Fresh Azurite check: `docker compose rm -sfv azurite && docker volume rm nextgen-minds_azurite-data && docker compose up -d azurite`, then e2e; the API creates container + CORS in Development.
- Risk to recheck: docker-compose runs Azurite with --skipApiVersionCheck, the CI service uses the default command. Integration tests (Testcontainers, no flag) pass on 3.38.0, so fine today; watch if the Azure SDK is bumped.
