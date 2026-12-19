# M4 hookup guide — Utility Bills and Monthly Statement (backend repo)

This is the backend-side checklist for the paused Member 4 (M4) billing module. The same hookup is described from the frontend side in `MessMate-BD-Web/M4_HOOKUP_GUIDE.md`; keep both in sync. No M4 backend code was added in this wave.

## 1. What exists today

| Piece | Where | State |
| --- | --- | --- |
| Entities | `MessMate.DAL/Model/FixedUtilityBill.cs`, `MonthlyStatement.cs` | Shells only (Id, MessId, Month, Category, Amount, Note, AddedByUserId, CreatedAt / TotalMeals, MealRate, MealCost, UtilityShare, TotalDeposit, FinalBalance, GeneratedAt) |
| DbSets + precision | `MessMate.DAL/EF/AppDbContext.cs` | `FixedUtilityBills`, `MonthlyStatements` mapped; amounts `decimal(18,2)` |
| Registration stubs | `MessMate.DAL/DI/BillingDalRegistration.cs` (`AddBillingDal`), `MessMate.BLL/DI/BillingBllRegistration.cs` | Empty, "registered by member 4" |
| Controllers / service / repository / migrations | — | **Do not exist.** No `UtilityBillController`, `StatementController`, `BillingService`, `BillingRepository` |
| Live Neon tables | `FixedUtilityBills`, `MonthlyStatements` | Already created by `EnsureCreated()` from the model shells |
| 7 route templates | `postman/MessMate_Full_API.postman_collection.json` → folder `[Pending M4 Merge] Utility Bills & Monthly Statement` | Skipped while collection variable `enableM4=false` |
| Frontend | `MessMate-BD-Web/src/api/billing.ts`, `src/config/features.ts` | `ENABLE_M4_BILLING_API = false`; preview pages, zero network calls |
| API docs | `docs/NOTION_API_DOCS.md` → M4 section | "Pending M4 Merge" |

The seven routes (overview lines 193–199):

| # | Method | Path | Role |
| --- | --- | --- | --- |
| 1 | POST | `/api/utilitybills` | `MessManager` |
| 2 | GET | `/api/utilitybills?month=YYYY-MM` | Member |
| 3 | PUT | `/api/utilitybills/{id}` | `MessManager` |
| 4 | DELETE | `/api/utilitybills/{id}` | `MessManager` |
| 5 | POST | `/api/statements/generate?month=YYYY-MM` | `MessManager` |
| 6 | GET | `/api/statements?month=YYYY-MM` | Member |
| 7 | GET | `/api/statements/my?month=YYYY-MM` | Member |

## 2. WARNING — `EnsureCreated` does not alter existing tables

`MessMate/Program.cs` runs `Database.EnsureCreated()` on every Postgres (Neon) boot. On the first boot that created **all ten tables**, including `FixedUtilityBills` and `MonthlyStatements`, from the current model shells. `EnsureCreated()` creates a schema only when the database has no tables; it **never** runs `ALTER TABLE` afterwards.

So after the M4 branch merges, any change Member 4 made to the two entities (for example `MemberName` or `BalanceStatus` columns, a longer `Category`, new indexes or constraints) will **not** appear in the live Neon database, and the new controllers will fail at runtime with errors like `column s."MemberName" does not exist`. Pick one of these before flipping the frontend flag:

1. **Recreate the Neon database (simplest for this project).** Drop and recreate the schema/branch or the Neon project so the next Render boot runs `EnsureCreated()` with the merged models. Every row is test data, so nothing real is lost — but the fixture accounts from §3 must be seeded again. After the fresh boot check `GET /health/ready` returns 200 and the `FixedUtilityBills` columns match the entities.
2. **Add EF migrations (the proper long-term path).** Run `dotnet ef migrations add AddBilling` against the **SQL Server** provider (`DatabaseProvider=SqlServer`, LocalDB) and apply it to Neon separately (for example `dotnet ef database update` with `DatabaseProvider=Postgres` and the Neon connection string, or a small idempotent `CREATE TABLE IF NOT EXISTS` / `ALTER TABLE ... ADD COLUMN IF NOT EXISTS` SQL script). Remember local SQL Server stays the default provider; Postgres is opt-in only through `DatabaseProvider=Postgres`.

Do not rely on "it worked locally": LocalDB uses the `InitialCreate` migration, Neon uses `EnsureCreated`. Verify both.

## 3. Checklist when the M4 backend merges

1. **Build and run locally.** `dotnet build MessMate.slnx -c Release`, then start the API in Development (`http://localhost:5011`) and save `http://localhost:5011/openapi/v1.json`. Compare the real paths, DTO names, casing, envelopes, status codes and enums (`Wifi` vs `Wi-Fi`, `201` vs `200`, bare DTO vs wrapper) with the assumptions listed in `docs/NOTION_API_DOCS.md` and `MessMate-BD-Web/src/api/billing.ts`.
2. **Fix the Neon schema.** Apply §2 (recreate or migrate). Confirm the live tables have every column the merged entities expect.
3. **Re-seed the live fixtures if the DB was recreated.** Verified accounts with password `Passw0rd!A`: `manager1@test.local` (Manager One, MessManager, owns the main mess), `boarder1@test.local` (Boarder One, same mess), `manager2@test.local` (Manager Two, MessManager, no mess), `boarder2@test.local`, `boarder3@test.local` (Boarders, no mess). Register each through the API and verify with the OTP printed as `[OTP] email code purpose` in the Render log (Render free blocks outbound SMTP, so `EmailService` falls back to that log line; see commit `e2e3823`).
4. **Update the Postman collection.**
   - Rename the folder `[Pending M4 Merge] Utility Bills & Monthly Statement` to `M4 - Utility Bills & Monthly Statements`.
   - Remove the folder pre-request script that calls `pm.execution.skipRequest()` (or set collection variable `enableM4=true` while you compare).
   - Correct paths, bodies and assertions to match the real controllers; keep the auto-save JWT and the three tokens (`managerToken`, `boarderToken`, `manager2Token`).
   - Sanity-check the statement arithmetic from `docs/NOTION_API_DOCS.md`: meal rate = approved bazar ÷ total meals; meal cost = meals × rate; utility share = fixed bills ÷ members; balance = deposits − (meal cost + utility share); all balances sum to `৳0.00`.
   - Run `npx newman run postman/MessMate_Full_API.postman_collection.json -e postman/messmate-live.postman_environment.json --reporters cli,htmlextra` against the live backend and rerun the local environment (`postman/messmate-local.postman_environment.json`). Regenerate `MessMate-BD-Web/artifacts/newman-report.html`.
5. **Flip the frontend flag — last.** In `MessMate-BD-Web`: reconcile `src/api/billing.ts` with the generated `src/api/schema.d.ts`, run `npm run build`, then set `ENABLE_M4_BILLING_API = true` in `src/config/features.ts`, finish the live pages and rerun the checks in `MessMate-BD-Web/M4_HOOKUP_GUIDE.md` §4 and §7.
6. **Update the API docs.** In `docs/NOTION_API_DOCS.md`, move the M4 section from "Pending M4 Merge" to "LIVE" with the real request/response shapes, then publish it to Notion (see §5).
7. **Commit** in small plain-English batches (no `chore:`/`feat:` prefixes). Never commit `.env*`, `appsettings.Development.json`, connection strings or tokens.

## 4. Boundaries that still hold

- Until the merge: no `UtilityBillController`, `StatementController`, `BillingService`, `BillingRepository`, and no migration changes in this repo.
- No new paid services; Render/Neon/Vercel stay on free tiers.
- Local SQL Server remains the default `DatabaseProvider`; Postgres is used only when `DatabaseProvider=Postgres`.

## 5. Notion publishing status

Notion publishing is blocked because no page is shared with the internal `MCP` integration (`API-post-search` returns zero pages; workspace-level page creation returns 400 for internal integrations). To unblock: open any Notion page → **Share** → invite **MCP** → copy the page id as `parent.page_id`, then create the "MessMate BD — API Documentation" page under it from the content of `docs/NOTION_API_DOCS.md`.
