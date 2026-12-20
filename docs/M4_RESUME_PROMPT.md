# M4 resume prompt (paste into the future session when Member 4 merges)

You are resuming Member 4 (Utility Bills and Monthly Statement) for MessMate BD. Two repos live side by side: the backend `MessMate` (ASP.NET Core, branch `main`) and the frontend `MessMate-BD-Web` (React + Vite, branch `main`). Member 4's backend controllers have now merged into the backend repo. The frontend billing UI was already built behind a feature flag, and seven Postman templates plus the Notion backup docs are waiting for this moment. Your job is to connect everything for real and remove the "pending" labels.

## Read first

1. `MessMate/M4_HOOKUP_GUIDE.md` — what exists, the `EnsureCreated` warning, the backend checklist.
2. `MessMate-BD-Web/M4_HOOKUP_GUIDE.md` — the flag, the seven hooks, the assumed types, the live-page gaps.
3. `MessMate-BD-Web/DESIGN-CONTRACT.md` §6.7, §6.8, §12, §13 — Utility Bills and Monthly Statement layouts and the finish-gate checklist.
4. `MessMate/docs/NOTION_API_DOCS.md` — M4 section (assumed routes and formulas; Notion publish is pending a shared parent page).
5. `MessMate/postman/MessMate_Full_API.postman_collection.json` — folder `[Pending M4 Merge] Utility Bills & Monthly Statement` and the collection description.
6. Code: `MessMate/MessMate/Controllers/`, `MessMate.BLL/Services/`, `MessMate.DAL/Repositories/`, `MessMate.DAL/Model/FixedUtilityBill.cs`, `MonthlyStatement.cs`; frontend `src/config/features.ts`, `src/api/billing.ts`, `src/pages/billing/*`.

## Do this, in order

### A. Backend verification

1. `dotnet build MessMate.slnx -c Release`. Pull the real contract: start the API locally in Development on `http://localhost:5011`, save `http://localhost:5011/openapi/v1.json`.
2. Compare the real M4 controllers with the seven listed routes (`/api/utilitybills` POST/GET/PUT/DELETE, `/api/statements/generate`, `/api/statements`, `/api/statements/my`) and with the assumed DTOs in `NOTION_API_DOCS.md` and `src/api/billing.ts`. Record every difference (path, body field, casing, status code, envelope, enum like `Wifi` vs `Wi-Fi`).
3. **Database schema on Neon.** `MessMate/Program.cs` runs `Database.EnsureCreated()` for Postgres, which does **not** alter existing tables. The live Neon DB already has `FixedUtilityBills` and `MonthlyStatements` built from the old model shells. If M4's merge changed those entities at all, either recreate the Neon database (drop/recreate the schema/branch so the next Render boot creates all tables from the merged models) or add EF migrations on the SQL Server provider and apply the equivalent to Neon. Verify `GET https://messmate-bd-live.onrender.com/health/ready` returns 200 afterwards and the columns match.
4. If Neon was recreated, re-seed the live smoke fixture with verified accounts (password `Passw0rd!A`): `manager1@test.local` (Manager One, MessManager, owns the main mess), `boarder1@test.local` (Boarder One, Boarder, same mess), `manager2@test.local` (Manager Two, MessManager, no mess), `boarder2@test.local`, `boarder3@test.local` (Boarders, no mess). Register through the API; Render free blocks SMTP, so `EmailService` prints `[OTP] email code purpose` to the Render log — read the code there and call `/api/auth/verify-otp`.

### B. Postman + live API proof

5. Update `MessMate/postman/MessMate_Full_API.postman_collection.json`:
   - Rename the folder to `M4 - Utility Bills & Monthly Statements`.
   - Remove the folder pre-request `pm.execution.skipRequest()` (or set collection variable `enableM4=true` while testing).
   - Fix paths, bodies and assertions to match the real controllers. Keep the auto-save JWT script and tokens `managerToken`, `boarderToken`, `manager2Token`.
   - Reset transactional rows in Neon (deposits, bazar, meal-off, meals, invitations; free `manager2`/`boarder2`/`boarder3`; delete manager2's mess) so the M1 flow can run from a clean state again, then run live:
     ```bash
     npx -y -p newman -p newman-reporter-htmlextra newman run MessMate/postman/MessMate_Full_API.postman_collection.json -e MessMate/postman/messmate-live.postman_environment.json --reporters cli,htmlextra --reporter-htmlextra-export "MessMate-BD-Web/artifacts/newman-report.html" --timeout-request 60000
     ```
     Every request must pass, including the seven M4 ones. Also run the local environment (`messmate-local.postman_environment.json`, `enableM4=true`).
   - Sanity-check the statement maths with the M4 tests: meal rate = approved bazar ÷ total meals; meal cost = meals × rate; utility share = fixed bills ÷ members; balance = deposits − (meal cost + utility share); the sum of every member's balance is `৳0.00`.

### C. Frontend hookup

6. Regenerate types: `npm run api:types` (writes `src/api/schema.d.ts`; `openapi.local.json` stays untracked). Reconcile `src/api/billing.ts` (routes, request DTOs, response DTOs, envelopes, status codes, category enum, generate return type). Keep the seven hooks, query keys `["utilitybills", month]`, `["statements", month]`, `["statements", "my", month]` and the invalidations.
7. Only after `npm run build` is green: set `ENABLE_M4_BILLING_API = true` in `src/config/features.ts`.
8. Complete `BillsLive.tsx` and `StatementLive.tsx`: manager add/edit/delete bill forms with confirm before delete, per-member share from the real member count, manager-only "Generate statement", the member's "Your line" card from `useMyStatement(month)`, the "Balances add up to ৳0.00" proof line. Remove the preview banner/sample captions (`BillsPreview`, `StatementPreview`, `M4PreviewBanner`, `sample.ts`) once live is verified.
9. Run the M4 flows end to end against the real API with manager and member accounts: loading, empty, error, 403 handling, bills CRUD, generate → statements appear, my statement, and the network log showing only the seven M4 routes (no billing requests when logged out). Check arithmetic against real output.
10. Run the gates: `npm run build`, then `DESIGN-CONTRACT.md` §13 passes on `/bills` and `/statement` in light and dark at 390px and 1440px, keyboard walkthrough, reduced motion, axe/Lighthouse.

### D. Docs + publish

11. Update `MessMate/docs/NOTION_API_DOCS.md`: move M4 to LIVE with the real shapes and remove the "Pending M4 Merge" status. Publish to Notion once a parent page is shared with the `MCP` integration (page → Share → MCP; then create the page under that `parent.page_id`). If Notion is still not shared, keep the local Markdown backup and say so in the report — do not claim it was published.
12. Update `MessMate/M4_HOOKUP_GUIDE.md` and `MessMate-BD-Web/M4_HOOKUP_GUIDE.md` (mark M4 connected, record what differed from the assumed shapes), the frontend `README.md` status, and `MessMate-BD-Web/DECISIONS.md`.
13. Replace the `[Pending M4 Merge]` wording wherever it still appears in docs, and update `LIVE-URLS.md` ("M4 billing backend: not deployed" limit no longer applies).

## Hard rules

- Commit in small atomic batches with plain English messages (no `chore:`/`feat:`/`fix:` prefixes). Never commit `.env*`, `.secrets/`, `appsettings.Development.json`, `openapi.local.json`, connection strings or tokens.
- Free tiers only; local SQL Server stays the default `DatabaseProvider`.
- Do not invent endpoint shapes: read the merged controllers and regenerate OpenAPI.
- Report any check you could not run instead of claiming it passed.
