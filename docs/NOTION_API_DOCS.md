# MessMate BD API Documentation

**MessMate BD: Shared Mess Meal, Expense, and Monthly Bill Management Web API**

The backend is a .NET 10 ASP.NET Core Web API in `MessMate-BD`. All controllers for M1 to M4 live in `MessMate/Controllers/*.cs`.

- Live base URL: `https://messmate-bd-live.onrender.com` (Render free, Singapore)
- Local base URL: `http://localhost:5011` (see `MessMate/Properties/launchSettings.json`)
- Postman: `postman/MessMate_Full_API.postman_collection.json` (plus the 4 separate member collections `M1_Auth_Mess_Invitations.postman_collection.json`, `M2_Meals_MealOff.postman_collection.json`, `M3_Bazar_Deposits.postman_collection.json`, `M4_UtilityBills_Statements.postman_collection.json`) with `postman/MessMate_Live_Render.postman_environment.json` and `postman/MessMate_Local.postman_environment.json`
- Last live M1 to M3 Newman run (2026-12-19): 67 requests, 107 assertions, 0 failed (`artifacts/newman-report.html` in `MessMate-BD-Web`). M4 merged into `main` on 2026-12-20 with 62 integration checks passing before merge (`reviews/PR_M4_Billing_Audit_Report.md`), and all 39 endpoints are now enabled in the Postman collection.

## Team Contributors

| Member | AIUB ID | Module | Role | GitHub |
| --- | --- | --- | --- | --- |
| **Member 1 (Md. Morshed Milton)** | `23-51579-2` | Foundation, Auth & Mess Module | 3-tier architecture setup, database & migrations, JWT authentication with real-time email OTP, custom guards, mess & dual invite management, PR reviews, Postman merging, Notion API docs, and frontend integration. | [morshedmilton](https://github.com/morshedmilton) |
| **Member 2 (Sadiya Mohon Auti)** | `23-52092-2` | Meals & Meal Off Module | Daily meal entry tracking, meal-off request and manager approval workflow, DTOs/mapping, and module API testing. | [auti11](https://github.com/auti11) |
| **Member 3 (Istiar Hossain Munna)** | `23-51596-2` | Bazar & Deposits Module | Shared grocery expense tracking, personal-pocket auto-deposit approval logic, member-wise deposit ledger, DTOs/mapping, and module API testing. | [MUNNA6633](https://github.com/MUNNA6633) |
| **Member 4 (Mohammad Ashraf Hossen)** | `23-54672-3` | Utility Bills & Monthly Statement Engine | Fixed utility bill management, automated meal rate and final member balance calculation, DTOs/mapping, and module API testing. | [ANsiete](https://github.com/ANsiete) |

## How auth works

- Protected routes take `Authorization: Bearer <JWT>`. Get a token from `POST /api/auth/login`.
- JWT claims, checked against a live token: `nameidentifier` (user id), `name` (username), `role` (`MessManager` or `Boarder`), `MessId` (empty until the user creates or joins a mess), `exp` (24 h). The issuer is `MessMate` and the audience is `MessMateUsers`.
- Guards live in `MessMate/Guard/`:
  - `JwtAuthGuard` returns 401 when the token is missing or broken.
  - `RoleGuard("MessManager")` returns 403 for other roles.
  - `MessMemberGuard` returns 403 when the token has no `MessId` claim.
- `POST /api/mess`, `POST /api/invitations/{id}/accept` and `POST /api/invitations/accept-by-token/{token}` return a refreshed token that has the new `MessId`. Clients need to swap their stored token for it.
- A request always works on the mess from the JWT `MessId` claim. Never on the body.

## Live smoke fixture

Each fixture account verifies its email once. OTP rows sit in `OtpVerifications`. On live, the code shows up in the Render log as `[OTP] email code purpose` because Render free blocks outbound SMTP. The password for every fixture account is `Passw0rd!A`.

| Account | Name | Role | Mess |
| --- | --- | --- | --- |
| `manager1@test.local` | Manager One | MessManager | main test mess (owner) |
| `boarder1@test.local` | Boarder One | Boarder | main test mess |
| `manager2@test.local` | Manager Two | MessManager | none (creates "Smoke Mess" during the run) |
| `boarder2@test.local` | Boarder Two | Boarder | none (accepts invitation, then removed) |
| `boarder3@test.local` | Boarder Three | Boarder | none (rejects invite, accepts link, then removed) |

---

## M1: Auth, Mess, Invitations (18 endpoints) - LIVE

Owner: Member 1 (Md. Morshed Milton) | ID: `23-51579-2` | GitHub: [morshedmilton](https://github.com/morshedmilton)

### Auth (6)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/auth/register` | public | Create an account and email a 6-digit code | 200 `{ message }`; 400 when username/email is taken or role is not `MessManager`/`Boarder` |
| POST | `/api/auth/verify-otp` | public | Verify the register code (calling it twice is fine: an already verified email still gets 200) | 200; 400 wrong/expired code |
| POST | `/api/auth/resend-otp` | public | Send a fresh register code | 200; 400 unknown or already verified email |
| POST | `/api/auth/login` | public | Email or username plus password gives a JWT | 200 `{ token, userId, fullName, username, email, role, messId, messName, expiresAt }`; 400 bad credentials or unverified email |
| POST | `/api/auth/forgot-password` | public | Email a reset code | 200; 404 unknown email |
| POST | `/api/auth/reset-password` | public | Set a new password with the emailed code | 200; 400 wrong code |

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
| POST | `/api/mess` | Bearer, `MessManager`, no mess yet | Create a mess. The caller becomes its manager | 200 `{ success, message, mess, token, expiresAt }`; 400 already in a mess |
| GET | `/api/mess/my` | Bearer, member of a mess | The caller's mess with its members | 200 `MessDto`; 403 no mess; 404 missing |
| PUT | `/api/mess/{id}` | Bearer, `MessManager` (owner) | Rename the mess or change its address | 200 `MessDto`; 400 not found / not owner |
| DELETE | `/api/mess/{id}/members/{userId}` | Bearer, `MessManager` (owner) | Remove a member (their `MessId` becomes null) | 200 `{ message }`; 400 not owner / not a member / target is manager |

Request bodies: Create Mess `{ name, address, currency }` (currency defaults to `BDT`); Update Mess `{ name, address }`.
`MessDto`: `{ id, name, address, currency, managerId, managerName, memberCount, createdAt, members[] }`; each member `{ userId, fullName, username, email, role, joinedAt }`.

### Invitations (8)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| GET | `/api/invitations/search-user?username=...` | Bearer, `MessManager` | Find users who are not already in the manager's mess | 200 `[{ userId, username, fullName }]`; 400 no mess |
| POST | `/api/invitations/by-username` | Bearer, `MessManager` | Send a username invite (valid 7 days) | 200 `{ message, invitation }`; 400 unknown user, already in a mess, or pending invite exists |
| POST | `/api/invitations/link` | Bearer, `MessManager` | Create a shareable invite link | 200 `{ inviteToken, inviteLink, expiresAt }`; 403 not the owner |
| GET | `/api/invitations/my-notifications` | Bearer | Pending invitations for the caller | 200 `InvitationDto[]` |
| GET | `/api/invitations/preview/{token}` | public | Preview a link invite (mess name/address/manager, `isValid`) | 200; 404 unknown token |
| POST | `/api/invitations/{id}/accept` | Bearer (invited user) | Accept a username invite and join the mess | 200 `{ message, invitation, token, expiresAt }`; 400 wrong user / answered / expired / already in a mess |
| POST | `/api/invitations/{id}/reject` | Bearer (invited user) | Reject an invitation | 200 `{ message }`; 400 wrong user / already answered |
| POST | `/api/invitations/accept-by-token/{token}` | Bearer | Join through a link invite | 200 `{ message, invitation, token, expiresAt }`; 400 invalid / answered / expired / already in a mess |

Request bodies: Invite By Username `{ username }`; Create Invite Link, Accept, Reject, Accept By Token: `{}` (empty JSON body).
`InvitationDto`: `{ id, messId, messName, invitedByUsername, inviteType, status, expiresAt, createdAt }`; statuses `Pending`, `Accepted`, `Rejected`, `Expired`.

---

## M2: Meals and Meal Off (7 endpoints) - LIVE

Owner: Member 2 (Sadiya Mohon Auti) | ID: `23-52092-2` | GitHub: [auti11](https://github.com/auti11)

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

## M3: Bazar and Deposits (7 endpoints) - LIVE

Owner: Member 3 (Istiar Hossain Munna) | ID: `23-51596-2` | GitHub: [MUNNA6633](https://github.com/MUNNA6633)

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

## M4: Utility Bills and Monthly Statement (7 endpoints) - LIVE

Owner: Member 4 (Mohammad Ashraf Hossen) | ID: `23-54672-3` | GitHub: [ANsiete](https://github.com/ANsiete)

### Utility Bills (4)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/utilitybills` | Bearer, `MessManager` | Add a fixed utility bill for a month | 201 `UtilityBillDto`; 400 invalid month, category or amount; 403 boarder |
| GET | `/api/utilitybills?month=YYYY-MM` | Bearer, member | Utility bills of the mess in that month | 200 `UtilityBillDto[]`; 400 bad month format |
| PUT | `/api/utilitybills/{id}` | Bearer, `MessManager` | Update category, amount or note on a bill | 200 `UtilityBillDto`; 400 invalid category or amount; 403 boarder; 404 unknown id |
| DELETE | `/api/utilitybills/{id}` | Bearer, `MessManager` | Delete a utility bill | 204 No Content; 403 boarder; 404 unknown id |

Bodies and fields:
- Create body: `{ month: "YYYY-MM", category, amount, note? }`. `category` must be `Rent`, `Gas`, `Electricity`, `Maid`, `Wifi`, or `Other`. `amount` must be positive (`0.01` minimum) with up to 2 decimal places. `month` rejects `9999-12`.
- Update body: `{ category, amount, note? }`.
- `UtilityBillDto`: `{ id, messId, month, category, amount, note, addedByUserId, createdAt }`. When `note` is omitted or null, it is stored as `""`.

### Monthly Statements (3)

| Method | Path | Auth | Purpose | Success |
| --- | --- | --- | --- | --- |
| POST | `/api/statements/generate?month=YYYY-MM` | Bearer, `MessManager` | Compute and save statements for all active mess members (replaces old statements for that month) | 200 `MonthlyStatementDto[]`; 400 bad month format or no mess members; 403 boarder |
| GET | `/api/statements?month=YYYY-MM` | Bearer, member | All saved statements of the mess for that month | 200 `MonthlyStatementDto[]`; 400 bad month format |
| GET | `/api/statements/my?month=YYYY-MM` | Bearer, member | The caller's own saved statement for that month | 200 `MonthlyStatementDto`; 400 bad month format; 404 statement not found |

`MonthlyStatementDto`: `{ id, messId, userId, memberName, month, totalMeals, mealRate, mealCost, utilityShare, totalDeposit, finalBalance, balanceStatus, generatedAt }`.
- `balanceStatus` is `"Refundable"` (`finalBalance > 0`), `"Payable"` (`finalBalance < 0`), or `"Settled"` (`finalBalance == 0`).
- Statement rules: meal rate = approved bazar / total meals (`0` when total meals is `0`). Meals and deposits from users who left the mess are excluded. Utility bills are split equally across active members. Cumulative rounding (2 decimal places, away from zero) keeps total meal cost equal to approved bazar and total utility share equal to total utility bills. `finalBalance = totalDeposit - (mealCost + utilityShare)`.

---

## Endpoint count

| Module | Owner | Endpoints | Status | Live run |
| --- | --- | --- | --- | --- |
| M1 Auth, Mess, Invitations | Member 1 (Md. Morshed Milton) | 18 | LIVE | Passed |
| M2 Meals, Meal Off | Member 2 (Sadiya Mohon Auti) | 7 | LIVE | Passed |
| M3 Bazar, Deposits | Member 3 (Istiar Hossain Munna) | 7 | LIVE | Passed |
| M4 Utility Bills, Statement | Member 4 (Mohammad Ashraf Hossen) | 7 | LIVE | Merged (62/62 pre-merge checks passed) |
| Total | 4 Members | 39 | 39 of 39 live | All 39 endpoints active in Postman |
