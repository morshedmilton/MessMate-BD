Notion publish pending: share any Notion page with the MCP integration (page -> Share -> MCP) and paste it as parent.page_id; then re-run the publish step.

# MessMate BD — API Documentation

Backend: ASP.NET Core (.NET 10) Web API in `MessMate-BD`. Source: `MessMate/Controllers/*.cs` (M1–M3); M4 controllers do not exist yet.
Live base URL: `https://messmate-bd.onrender.com` (Render free, Singapore). Local base URL: `http://localhost:5011` (`MessMate/Properties/launchSettings.json`).
Postman: `postman/MessMate_Full_API.postman_collection.json` with `postman/messmate-live.postman_environment.json` and `postman/messmate-local.postman_environment.json`.
Last live run (2026-12-19): 67 requests, 107 assertions, 0 failed, 7 M4 templates skipped — `artifacts/newman-report.html` in `MessMate-BD-Web`.

## How auth works

- Every protected route takes `Authorization: Bearer <JWT>`. Get a token from `POST /api/auth/login`.
- JWT claims (verified from a live token): `nameidentifier` (user id), `name` (username), `role` (`MessManager` or `Boarder`), `MessId` (empty until the user creates or joins a mess), `exp` (24 h), issuer `MessMate`, audience `MessMateUsers`.
- Guards (`MessMate/Guard/`): `JwtAuthGuard` → 401 when the token is missing/broken; `RoleGuard("MessManager")` → 403 for other roles; `MessMemberGuard` → 403 when the token has no `MessId` claim.
- After `POST /api/mess`, `POST /api/invitations/{id}/accept` or `POST /api/invitations/accept-by-token/{token}`, the response carries a **refreshed token** with the new `MessId`. Clients must replace their stored token.
- The mess a request touches always comes from the JWT `MessId` claim, never from the body.

## Live smoke fixture

Email verification is done once per fixture account (OTP rows are stored in `OtpVerifications`; on live the OTP is printed as `[OTP] email code purpose` in the Render log because Render free blocks outbound SMTP). Password for all fixtures: `Passw0rd!A`.

| Account | Name | Role | Mess |
| --- | --- | --- | --- |
| `manager1@test.local` | Manager One | MessManager | main test mess (owner) |
| `boarder1@test.local` | Boarder One | Boarder | main test mess |
| `manager2@test.local` | Manager Two | MessManager | none (creates "Smoke Mess" during the run) |
| `boarder2@test.local` | Boarder Two | Boarder | none (accepts invitation, then removed) |
| `boarder3@test.local` | Boarder Three | Boarder | none (rejects invite, accepts link, then removed) |

---

## M1 — Auth, Mess, Invitations (18 endpoints) — LIVE

### Auth (6)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/auth/register` | public | Create an account and email a 6-digit code | 200 `{ message }`; 400 when username/email is taken or role is not `MessManager`/`Boarder` |
| POST | `/api/auth/verify-otp` | public | Verify the register code (idempotent: an already-verified email answers 200) | 200; 400 wrong/expired code |
| POST | `/api/auth/resend-otp` | public | Issue a fresh register code | 200; 400 unknown or already-verified email |
| POST | `/api/auth/login` | public | Email or username + password → JWT | 200 `{ token, userId, fullName, username, email, role, messId, messName, expiresAt }`; 400 bad credentials or unverified email |
| POST | `/api/auth/forgot-password` | public | Email a reset code | 200; 404 unknown email |
| POST | `/api/auth/reset-password` | public | Reset the password with the emailed code | 200; 400 wrong code |

Request bodies:
- Register: `{ fullName, username, email, password, role }` (`username` min 3, `password` min 6, `role` defaults to `Boarder`).
- Verify OTP: `{ email, otpCode }`.
- Resend OTP: `{ email }`.
- Login: `{ emailOrUsername, password }`.
- Forgot Password: `{ email }`.
- Reset Password: `{ email, otpCode, newPassword }` (`otpCode` and `newPassword` min 6).

### Mess (4)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/mess` | Bearer, `MessManager`, no mess yet | Create a mess; caller becomes its manager | 200 `{ success, message, mess, token, expiresAt }`; 400 already in a mess |
| GET | `/api/mess/my` | Bearer, member of a mess | The caller's mess with its members | 200 `MessDto`; 403 no mess; 404 missing |
| PUT | `/api/mess/{id}` | Bearer, `MessManager` (owner) | Rename / change address | 200 `MessDto`; 400 not found / not owner |
| DELETE | `/api/mess/{id}/members/{userId}` | Bearer, `MessManager` (owner) | Remove a member (sets their `MessId` to null) | 200 `{ message }`; 400 not owner / not a member / target is manager |

Request bodies: Create Mess `{ name, address, currency }` (currency defaults to `BDT`); Update Mess `{ name, address }`.
`MessDto`: `{ id, name, address, currency, managerId, managerName, memberCount, createdAt, members[] }`; each member `{ userId, fullName, username, email, role, joinedAt }`.

### Invitations (8)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| GET | `/api/invitations/search-user?username=...` | Bearer, `MessManager` | Find users not already in the manager's mess | 200 `[{ userId, username, fullName }]`; 400 no mess |
| POST | `/api/invitations/by-username` | Bearer, `MessManager` | Send a username invite (valid 7 days) | 200 `{ message, invitation }`; 400 unknown user, already in a mess, or pending invite exists |
| POST | `/api/invitations/link` | Bearer, `MessManager` | Create a shareable invite link | 200 `{ inviteToken, inviteLink, expiresAt }`; 403 not the owner |
| GET | `/api/invitations/my-notifications` | Bearer | Pending invitations for the caller | 200 `InvitationDto[]` |
| GET | `/api/invitations/preview/{token}` | public | Preview a link invite (mess name/address/manager, `isValid`) | 200; 404 unknown token |
| POST | `/api/invitations/{id}/accept` | Bearer (invited user) | Accept a username invite and join the mess | 200 `{ message, invitation, token, expiresAt }`; 400 wrong user / answered / expired / already in a mess |
| POST | `/api/invitations/{id}/reject` | Bearer (invited user) | Reject an invitation | 200 `{ message }`; 400 wrong user / already answered |
| POST | `/api/invitations/accept-by-token/{token}` | Bearer | Join via a link invite | 200 `{ message, invitation, token, expiresAt }`; 400 invalid / answered / expired / already in a mess |

Request bodies: Invite By Username `{ username }`; Create Invite Link, Accept, Reject, Accept By Token: `{}` (empty JSON body).
`InvitationDto`: `{ id, messId, messName, invitedByUsername, inviteType, status, expiresAt, createdAt }`; statuses `Pending`, `Accepted`, `Rejected`, `Expired`.

---

## M2 — Meals and Meal Off (7 endpoints) — LIVE

### Meals (4)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/meals` | Bearer, member | Add a meal entry for a date (one per member per day) | 201 `MealDto`; 400 negative count, missing date or duplicate day |
| GET | `/api/meals?month=YYYY-MM` | Bearer, member | All entries of the mess in that month | 200 `MealDto[]`; 400 bad month format |
| PUT | `/api/meals/{id}` | Bearer, owner or `MessManager` | Update counts (the server recomputes `totalMeals`) | 200 `MealDto`; 403 another member's entry; 404 unknown id; 400 negative count |
| DELETE | `/api/meals/{id}` | Bearer, `MessManager` | Delete an entry | 200 `{ message }`; 403 boarder; 404 unknown id |

Bodies: Create `{ mealDate: "YYYY-MM-DD", breakfast, lunch, dinner }`; Update `{ breakfast, lunch, dinner }`.
`MealDto`: `{ id, userId, userName, mealDate, breakfast, lunch, dinner, totalMeals, createdAt }`; `totalMeals = breakfast + lunch + dinner`.

### Meal Off (3)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/mealoff` | Bearer, member | Request meal-off for a date range | 201 `MealOffDto` (status `Pending`); 400 `toDate` before `fromDate` |
| GET | `/api/mealoff` | Bearer, member | All meal-off requests of the mess | 200 `MealOffDto[]` |
| PUT | `/api/mealoff/{id}/review` | Bearer, `MessManager` | Approve (`Approved`) or reject (`Rejected`) a pending request | 200 `MealOffDto`; 403 boarder; 400 already reviewed or bad status |

Bodies: Create `{ fromDate, toDate, reason }`; Review `{ status: "Approved" | "Rejected" }`.
`MealOffDto`: `{ id, userId, userName, fromDate, toDate, reason, status, reviewedByUserId, reviewedAt }`.

---

## M3 — Bazar and Deposits (7 endpoints) — LIVE

### Bazar (4)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/bazar` | Bearer, member | Add a bazar expense (`paidFrom`: `MessFund` or `PersonalPocket`) | 201 `BazarDto` (status `Pending`); 400 negative amount or wrong `paidFrom` |
| GET | `/api/bazar?month=YYYY-MM` | Bearer, member | Bazar expenses of the mess in that month | 200 `BazarDto[]`; 400 bad month format |
| PUT | `/api/bazar/{id}/approve` | Bearer, `MessManager` | Approve an expense. Approving a `PersonalPocket` expense auto-creates an approved deposit (`sourceType: AutoFromPersonalBazar`) for the buyer | 200 `BazarDto`; 403 boarder; 400 already answered; 404 unknown id |
| PUT | `/api/bazar/{id}/reject` | Bearer, `MessManager` | Reject a pending expense | 200 `BazarDto`; 403 boarder; 400 already answered; 404 unknown id |

Create body: `{ expenseDate: "YYYY-MM-DD", itemsDescription, amount, paidFrom }`.
`BazarDto`: `{ id, buyerUserId, buyerName, expenseDate, itemsDescription, amount, paidFrom, status, approvedByUserId, createdAt }`; statuses `Pending`, `Approved`, `Rejected`.

### Deposits (3)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/deposits` | Bearer, member | Add a manual deposit (status `Pending`, `sourceType: Manual`) | 201 `DepositDto`; 400 negative amount |
| GET | `/api/deposits?month=YYYY-MM` | Bearer, member | Deposits of the mess in that month | 200 `DepositDto[]`; 400 bad month format |
| PUT | `/api/deposits/{id}/approve` | Bearer, `MessManager` | Approve a pending deposit | 200 `DepositDto`; 403 boarder; 400 already answered; 404 unknown id |

Create body: `{ amount, depositDate: "YYYY-MM-DD", note }`.
`DepositDto`: `{ id, userId, userName, amount, depositDate, note, sourceType, relatedBazarExpenseId, status, approvedByUserId, createdAt }`; `sourceType` is `Manual` or `AutoFromPersonalBazar`.

---

## M4 — Utility Bills and Monthly Statement (7 endpoints) — Pending M4 Merge

Status: **not implemented in the backend and not deployed.** By contract (`ENABLE_M4_BILLING_API = false` in `MessMate-BD-Web/src/config/features.ts`) the UI runs in preview mode and sends zero billing requests. The Postman collection has these seven routes in the `[Pending M4 Merge] Utility Bills & Monthly Statement` folder (skipped while `enableM4=false`). Paths and bodies are **assumed** from `docs/full project overview for (ai agents).md` lines 149–199 and `MessMate-BD-Web/src/api/billing.ts`; reconcile them when Member 4's controllers merge (see `M4_HOOKUP_GUIDE.md`).

| # | Method | Path | Role | Assumed body | Assumed success |
| --- | --- | --- | --- | --- | --- |
| 1 | POST | `/api/utilitybills` | `MessManager` | `{ month: "YYYY-MM", category: "Rent" \| "Gas" \| "Electricity" \| "Maid" \| "Wifi" \| "Other", amount, note? }` | 201 `UtilityBillDto` |
| 2 | GET | `/api/utilitybills?month=YYYY-MM` | Member | — | 200 `UtilityBillDto[]` |
| 3 | PUT | `/api/utilitybills/{id}` | `MessManager` | `{ category, amount, note? }` | 200 `UtilityBillDto` |
| 4 | DELETE | `/api/utilitybills/{id}` | `MessManager` | — | 200 or 204 |
| 5 | POST | `/api/statements/generate?month=YYYY-MM` | `MessManager` | — | 200 `MonthlyStatementDto[]` |
| 6 | GET | `/api/statements?month=YYYY-MM` | Member | — | 200 `MonthlyStatementDto[]` |
| 7 | GET | `/api/statements/my?month=YYYY-MM` | Member | — | 200 `MonthlyStatementDto` |

Assumed `UtilityBillDto`: `{ id, messId, month, category, amount, note, addedByUserId, createdAt }`.
Assumed `MonthlyStatementDto`: `{ id, messId, userId, month, totalMeals, mealRate, mealCost, utilityShare, totalDeposit, finalBalance, generatedAt }` (the overview also lists `memberName` and `balanceStatus: Refundable | Payable | Settled`).
Statement rules (overview lines 95–101): meal rate = approved bazar ÷ total meals; meal cost = member meals × meal rate; utility share = fixed bills ÷ member count (equal for everyone); balance = total deposits − (meal cost + utility share); the sum of all balances is ৳0.00.
Note: the Neon schema already has `FixedUtilityBills` and `MonthlyStatements` tables because `EnsureCreated()` built them from the M4 model shells; `EnsureCreated()` does not alter existing tables, so after the M4 merge either recreate the Neon database or add EF migrations (see `M4_HOOKUP_GUIDE.md`).

---

## Endpoint count

| Module | Endpoints | Status | Live run |
| --- | --- | --- | --- |
| M1 Auth, Mess, Invitations | 18 | LIVE | Passed |
| M2 Meals, Meal Off | 7 | LIVE | Passed |
| M3 Bazar, Deposits | 7 | LIVE | Passed |
| M4 Utility Bills, Statement | 7 | Pending M4 Merge | Skipped (routes not deployed) |
| **Total** | **39** | 32 live | 67 requests, 107 assertions, 0 failed |
