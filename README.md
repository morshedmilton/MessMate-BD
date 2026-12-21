# MessMate BD

**MessMate BD: Shared Mess Meal, Expense, and Monthly Bill Management Web API**

MessMate BD is a .NET 10 Web API for running a shared bachelor mess. It tracks daily meals, bazar costs, uneven member deposits, monthly utility bills, and final per-member balances.

## Live Links

- **Live Web App (Vercel):** https://messmate-bd-web.vercel.app
- **Live Backend API (Render):** https://messmate-bd-live.onrender.com (Health check: https://messmate-bd-live.onrender.com/health)
- **Live API Docs (Notion):** https://app.notion.com/p/MessMate-BD-API-Docs-43b511a6237880e7b066f908f6d81cc2
- **Frontend Repository:** https://github.com/morshedmilton/MessMate-BD-Web

## What MessMate BD Does

Living in a shared mess usually means messy spreadsheets or notebooks at the end of every month. MessMate BD keeps everything in one backend:

- **Account, Mess, and Invitations:** Users register with email OTP verification, log in with JWT tokens, create a mess as a `MessManager`, and invite `Boarder` members by username or a shareable invite link.
- **Daily Meals and Meal-Off Requests:** Members or managers log daily breakfast, lunch, and dinner counts. Members can also request meal-off date ranges, which the manager approves or rejects.
- **Bazar Expenses and Unequal Deposits:** Members do not have to deposit the exact same amount. Manual deposits wait for manager approval. For bazar shopping, the buyer picks `PaidFrom`:
  - `MessFund`: paid out of shared mess cash.
  - `PersonalPocket`: paid from the buyer's own pocket. When the manager approves the bazar, the backend automatically creates an approved `MemberDeposit` (`AutoFromPersonalBazar`) for that buyer in the same database transaction.
- **Utility Bills and 1-Click Monthly Statements:** The manager records fixed monthly bills (`Rent`, `Gas`, `Electricity`, `Maid`, `Wifi`, `Other`). With one call to `POST /api/statements/generate`, the API computes total meals, the monthly meal rate, each member's meal cost, their utility share, total deposits, and final balance (positive means they get money back, negative means they owe).

## Tech Stack

- **.NET 10 Web API** (`net10.0`)
- **3-Tier Architecture:**
  - `MessMate` (API controllers, `Program.cs`, and custom Guard filters)
  - `MessMate.BLL` (services, DTOs, AutoMapper profiles, email sender)
  - `MessMate.DAL` (EF Core `AppDbContext`, models, migrations, repositories)
- **Entity Framework Core 10**
- **Database:** SQL Server (LocalDB default in `appsettings.json` for local work) and Neon PostgreSQL (`Npgsql.EntityFrameworkCore.PostgreSQL`, selected in cloud when `DatabaseProvider` is set to `Postgres`)
- **Email OTP:** Brevo HTTP API (`https://api.brevo.com/v3/smtp/email`) for cloud hosts like Render that block outbound SMTP ports, plus a MailKit SMTP option for local setups
- **Mapping & Security:** AutoMapper 17, BCrypt password hashing, JWT Bearer authentication, and custom action filter guards (`JwtAuthGuard`, `MessMemberGuard`, `RoleGuard`)

## Team Contributors

| Member | AIUB ID | Module | Role | GitHub |
|---|---|---|---|---|
| **Member 1 (Md. Morshed Milton)** | `23-51579-2` | Foundation, Auth & Mess Module | 3-tier architecture setup, database & migrations, JWT authentication with real-time email OTP, custom guards, mess & dual invite management, PR reviews, Postman merging, Notion API docs, and frontend integration. | [morshedmilton](https://github.com/morshedmilton) |
| **Member 2 (Sadiya Mohon Auti)** | `23-52092-2` | Meals & Meal Off Module | Daily meal entry tracking, meal-off request and manager approval workflow, DTOs/mapping, and module API testing. | [auti11](https://github.com/auti11) |
| **Member 3 (Istiar Hossain Munna)** | `23-51596-2` | Bazar & Deposits Module | Shared grocery expense tracking, personal-pocket auto-deposit approval logic, member-wise deposit ledger, DTOs/mapping, and module API testing. | [MUNNA6633](https://github.com/MUNNA6633) |
| **Member 4 (Mohammad Ashraf Hossen)** | `23-54672-3` | Utility Bills & Monthly Statement Engine | Fixed utility bill management, automated meal rate and final member balance calculation, DTOs/mapping, and module API testing. | [ANsiete](https://github.com/ANsiete) |

## 4-Member Module and 10-Model Breakdown

The API is split across 4 modules, 9 controllers, and 39 controller endpoints (plus `/health` and `/health/ready` health checks in `Program.cs`).

| Module | Owner | Scope | Controllers & Route Prefixes | Endpoints |
|---|---|---|---|---|
| **M1** | Member 1 (Md. Morshed Milton) | Auth, Mess & Invitations | `AuthController` (`api/auth`, 6), `MessController` (`api/mess`, 4), `InvitationController` (`api/invitations`, 8) | **18** |
| **M2** | Member 2 (Sadiya Mohon Auti) | Meals & Meal-Off Requests | `MealController` (`api/meals`, 4), `MealOffController` (`api/mealoff`, 3) | **7** |
| **M3** | Member 3 (Istiar Hossain Munna) | Bazar Expenses & Deposits | `BazarController` (`api/bazar`, 4), `DepositController` (`api/deposits`, 3) | **7** |
| **M4** | Member 4 (Mohammad Ashraf Hossen) | Utility Bills & Statements | `UtilityBillController` (`api/utilitybills`, 4), `StatementController` (`api/statements`, 3) | **7** |
| **Total** | **4 Members** | | **9 Controllers** | **39** |

### Database Models (`MessMate.DAL/Model/`)

All 10 EF Core models live in `MessMate.DAL/Model/`:

1. `User`
2. `OtpVerification`
3. `Mess`
4. `MessInvitation`
5. `MealEntry`
6. `MealOffRequest`
7. `BazarExpense`
8. `MemberDeposit`
9. `FixedUtilityBill`
10. `MonthlyStatement`

## How to Run Locally

Make sure you have the **.NET 10 SDK** installed (`global.json` targets `10.0.405`) and **SQL Server LocalDB** (or update `ConnectionStrings:DefaultConnection` in `MessMate/appsettings.json`).

### Option 1: Visual Studio 2026

1. Open `MessMate.slnx` in Visual Studio 2026.
2. Set `MessMate` as the startup project.
3. Run `Update-Database` in the Package Manager Console (with `MessMate.DAL` as the default project) if you want to apply EF Core migrations manually, or start the app and let it initialize.
4. Press **F5** (or **Ctrl+F5**) to start the API on `http://localhost:5011`.

### Option 2: .NET CLI

From the repository root:

```bash
dotnet ef database update --project MessMate.DAL --startup-project MessMate
dotnet run --project MessMate
```

The API listens on `http://localhost:5011` (configured in `MessMate/Properties/launchSettings.json`).

## Testing with Postman

Ready-to-use Postman collections and environments are in the `postman/` folder.

### Environments

- `postman/MessMate_Local.postman_environment.json` (points `baseUrl` to `http://localhost:5011`)
- `postman/MessMate_Live_Render.postman_environment.json` (points `baseUrl` to `https://messmate-bd-live.onrender.com`)

### Collections

Import the full collection or any individual member collection:

- **Full API (all 39 requests):** `postman/MessMate_Full_API.postman_collection.json`
- **Member 1 (Md. Morshed Milton) (18 requests):** `postman/M1_Auth_Mess_Invitations.postman_collection.json`
- **Member 2 (Sadiya Mohon Auti) (7 requests):** `postman/M2_Meals_MealOff.postman_collection.json`
- **Member 3 (Istiar Hossain Munna) (7 requests):** `postman/M3_Bazar_Deposits.postman_collection.json`
- **Member 4 (Mohammad Ashraf Hossen) (7 requests):** `postman/M4_UtilityBills_Statements.postman_collection.json`

### Quick Import Steps

1. Open Postman and click **Import**.
2. Drag in the collection file(s) you want and one or both environment files from `postman/`.
3. Select **MessMate BD - Local** or **MessMate BD - Live Render** in the environment dropdown at the top right.
4. Run the Auth requests (`Register`, `Verify OTP`, `Login`) first, or paste a valid JWT into the environment's `token` variable, then test the protected routes.
