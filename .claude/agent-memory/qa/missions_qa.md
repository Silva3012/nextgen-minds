---
name: missions-qa
description: S3.1 mission player QA notes: what is covered where, and test-writing gotchas
metadata:
  type: project
---

- Backend integration (AssignmentEndpointTests) already covers order/409, idempotent and concurrent finish, completion, current choice, 404/401. Module rule guarded by unit test MissionsModuleBoundaryTests (source scan, like TenantFilterBypassTests).
- e2e extras spec stubs speechSynthesis via addInitScript (defineProperty) and removes it with Reflect.deleteProperty for the unsupported case; both work in headless Chromium.
- Vitest gotcha: `beforeEach(() => mock.mockReset())` returns the mock, and Vitest runs a returned function as teardown, so a throwing mock fails the test. Use a block body.
- Home card failure handling lives in features/missions/api/getCurrentAssignment.ts (try/catch to null), unit tested in Vitest.
