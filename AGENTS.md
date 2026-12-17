# AGENTS.md — read this before you write one line

You are Member 2, 3 or 4 (or the AI agent working for them). This file is the team contract.
If a chat instruction disagrees with this file, this file wins — ask M1 before you deviate.
Everything here is also the rule your AI agent must follow. Do not invent new patterns.

## 1. Sir-style code contract (checklist)

Tick every box before you open a pull request.

- [ ] **No expression-bodied members.** No `public int X => _x;`, no `void Do() => ...`.
      Write curly-brace bodies with named local variables, plain `if/else`, one `return`.
      Lambdas in LINQ (`x => x.MessId == messId`) and `CreateMap` calls are fine.
- [ ] **No over-engineering.** Controller -> BLL Service -> DAL Repository -> `AppDbContext`.
      No MediatR, no CQRS, no UnitOfWork wrapper, no `Result<T>`, no reflection helpers.
      One interface + one class per feature, nothing generic "for later".
- [ ] **Faculty file style.** Braced namespace, `private readonly` fields, constructor injection,
      `public async Task<T>` methods that really `await`, EF async calls
      (`ToListAsync`, `FirstOrDefaultAsync`, `SaveChangesAsync`), nullable types respected (`string?`).
- [ ] **DTO boundary is absolute.** A controller never touches `AppDbContext` or `MessMate.DAL.Model`,
      and never returns a DAL model. Request body in and response out are both
      `MessMate.BLL.DTOs.*` types, mapped with `IMapper`.
- [ ] **Identity from JWT claims only.** Never read `UserId`, `Role` or `MessId` from the request body.
- [ ] **Every query filters by `MessId`.** No exception, not even "my data only".
- [ ] **Short `//` comments say WHY** the line exists. No XML doc blocks.
- [ ] **If a rule makes your task impossible, say so.** Do not fake it.

## 2. Folder map and who owns what

```
MessMate/                      (API project)
  Program.cs                   M1   controller + JWT + CORS + DI wiring
  appsettings*.json            M1
  Guard/                       M1   helpers that read claims, throw 401/403
  Controllers/                 one file per feature, see table below
  MessMate.http                free to add your own requests

MessMate.BLL/                  (business layer)
  DependencyInjection.cs       M1   AddBll() calls every member's registration
  DI/AuthMess|Meal|Bazar|BillingBllRegistration.cs
                               one file per member — the only place you register services
  Services/                    one service per feature, see table
  DTOs/Auth, DTOs/Mess         M1
  Mapper/                      one Profile per member, e.g. MealProfile.cs
  MessMate.BLL.csproj          M1

MessMate.DAL/                  (data layer)
  DependencyInjection.cs       M1   AddDal() calls every member's registration
  DI/AuthMess|Meal|Bazar|BillingDalRegistration.cs
                               one file per member — the only place you register repositories
  EF/AppDbContext.cs           M1
  Migrations/                  M1 only
  Model/                       entities, split by owner (table below)
  Repositories/                one interface + one class per feature

MessMate.slnx, global.json     M1
```

| Feature area | Owner | Your files |
|---|---|---|
| Auth, Mess, Invitation | M1 | `Controllers/AuthController.cs`, `MessController.cs`, `InvitationController.cs`, matching services, DTOs/Auth, DTOs/Mess, `Model/User.cs`, `Mess.cs`, `MessInvitation.cs`, `OtpVerification.cs` |
| Meal, MealOff | M2 | `Controllers/MealController.cs`, `MealOffController.cs`, `Services/MealService.cs`, `MealOffService.cs`, `Repositories/MealRepository.cs`, `MealOffRepository.cs` (+ interfaces), `DTOs/Meal/`, `Mapper/MealProfile.cs`, `Model/MealEntry.cs`, `MealOffRequest.cs` |
| Bazar, Deposit | M3 | `Controllers/BazarController.cs`, `DepositController.cs`, `Services/BazarService.cs`, `DepositService.cs`, `Repositories/BazarRepository.cs`, `DepositRepository.cs` (+ interfaces), `DTOs/Bazar/`, `Mapper/BazarProfile.cs`, `Model/BazarExpense.cs`, `MemberDeposit.cs` |
| UtilityBill, Statement | M4 | `Controllers/UtilityBillController.cs`, `StatementController.cs`, `Services/UtilityBillService.cs`, `StatementService.cs`, `Repositories/UtilityBillRepository.cs`, `StatementRepository.cs` (+ interfaces), `DTOs/Billing/`, `Mapper/BillingProfile.cs`, `Model/FixedUtilityBill.cs`, `MonthlyStatement.cs` |

Create a `DTOs/<YourArea>/` folder if yours is not there yet. Only your own files, only your own
folder. Reading other people's files is fine; editing them is not.

## 3. Forbidden files — do not edit, do not delete

- `MessMate.slnx`, `global.json`, every `*.csproj`, `Program.cs`, `appsettings*.json`
- `MessMate.DAL/EF/AppDbContext.cs` and everything in `MessMate.DAL/Migrations/`
- `MessMate.DAL/DependencyInjection.cs`, `MessMate.BLL/DependencyInjection.cs`
- `MessMate/Guard/` files
- Any `DI/*Registration.cs` file that is not yours
- Another member's `Model/*.cs`, DTO folder, Profile, service, repository, controller
- `.gitignore`, `README.md`, `AGENTS.md`, `.mimosa/`, `bin/`, `obj/`

Need something changed in that list? Message M1 in the group. Do not "just fix it quickly" —
it is how two branches end up fighting over one file.

## 4. Start here

```bash
git clone <repo-url>
cd MessMate
git switch -c m2/meal            # your own branch: m2/..., m3/..., m4/...
dotnet build MessMate.slnx       # baseline must be green before you change anything
dotnet ef database update --project MessMate.DAL --startup-project MessMate
```

That one `dotnet ef database update` creates the whole schema. You do not need your own.

## 5. Register your stuff in your two files, nowhere else

M1 already wrote the stubs, so the build is green from day one. Fill the body:

`MessMate.DAL/DI/MealDalRegistration.cs` (M2 example)

```csharp
public static IServiceCollection AddMealDal(this IServiceCollection services)
{
    // M2's slice only: the meal repositories live here so no one else edits this file
    services.AddScoped<IMealRepository, MealRepository>();
    services.AddScoped<IMealOffRepository, MealOffRepository>();
    return services;
}
```

`MessMate.BLL/DI/MealBllRegistration.cs` (M2 example)

```csharp
public static IServiceCollection AddMealBll(this IServiceCollection services)
{
    // M2's slice only: services and the mapping profile for meals
    services.AddScoped<IMealService, MealService>();
    services.AddScoped<IMealOffService, MealOffService>();
    services.AddScoped<Profile, MealProfile>();
    return services;
}
```

`AddBll()` and `AddDal()` already call `AddMealDal()` / `AddMealBll()` etc. for all four members
(`MessMate.DAL/DependencyInjection.cs:15-18`, `MessMate.BLL/DependencyInjection.cs:14-17`),
so nobody edits a shared registration file. Never call `AddDbContext` yourself.

**Nobody adds a migration.** The schema is fixed for this release. If your feature truly needs a
column, ask M1, who changes the model and adds the migration. A migration created by you will
collide with everyone else's.

## 6. Identity: claims in, MessId everywhere

```csharp
using System.Security.Claims;

// The JWT is the only source of identity; a body field can be forged, a signed claim cannot.
var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
var username = User.FindFirstValue(ClaimTypes.Name)!;
var role = User.FindFirstValue(ClaimTypes.Role)!;
var messId = int.Parse(User.FindFirstValue("MessId")!);
```

Read those in the controller (or via a `Guard/` helper) and pass `userId` / `messId` / `role` into the
service as normal method arguments. The service never sees `HttpContext`, and the DTO never carries
`UserId` or `MessId` from the client.

```csharp
// Multi-tenant isolation: every query starts with the current mess, or it leaks other messes' data.
var rows = await _context.MealEntries
    .Where(e => e.MessId == messId)
    .ToListAsync();
```

When you save a new row, set `entity.MessId = messId` from the claim, never from the request body.
When you fetch by id, filter `Where(e => e.Id == id && e.MessId == messId)`, and return 404 when the
row is not yours — that also stops people probing other messes' ids.

## 7. Before you push, and how to push

```bash
dotnet build MessMate.slnx        # must end with "0 Error(s)" — warnings are tolerated
git status                        # only your own files are staged
git add MessMate/Controllers/MealController.cs MessMate.BLL/Services/MealService.cs
git commit -m "add meal create and list"
git push -u origin m2/meal
gh pr create --base m1/foundation-auth-mess --head m2/meal \
  --title "Meal: create and list entries" \
  --body "What changed, which endpoints, how I tested it"
```

- One feature per branch and per pull request. Small PRs get reviewed; big ones rot.
- Base branch is `m1/foundation-auth-mess` until it merges to `main`; after that, use `main`.
- A PR that does not build is closed without review.
- Commit messages are plain words: `add`, `fix`, `rename`, `remove`. No `chore`, no `refactor`.
- Never push to someone else's branch, never force-push, never push to the base branch.

Stuck for more than 30 minutes? Post the error text and the file name in the group. A blocked
teammate is cheaper than a silent one.
