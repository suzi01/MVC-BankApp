# Banking App — Product Requirements Document

**Author:** Suzannah Thompson
**Status:** Draft
**Last updated:** 2026-12-15

## 1. Summary

BankingApp is currently a single-user C# console application backed by SQLite, supporting card creation, login by card number + PIN, balance checks, income deposits, withdrawals, transfers, transaction history, PIN changes, and account closure.

This PRD covers two pieces of work:

- **Phase 0** — fix a small set of correctness bugs in the existing console app, which otherwise stays frozen.
- **Phase 1 (MVP)** — build a new ASP.NET Core MVC application, in its own repository and solution, backed by SQL Server running in Docker. It carries over all console functionality and adds a proper customer model (registration with personal details, username/password login, multiple cards per customer).

Later phases are captured as a directional backlog.

This is a learning project focused on practising MVC conventions (controllers, views, model binding, validation, DI) alongside the standard .NET web stack (EF Core, ASP.NET Core Identity). It is not a production banking system — scope and security requirements are set accordingly.

## 2. Goals

- Deliver an MVC application with feature parity with the console app, plus customer registration and multi-card support.
- Keep the console app's business rules (Luhn validation, card generation, transfer eligibility, balance math) unchanged, **except for the fixes listed in §5 and §6.6**.
- Establish patterns (service layer, ViewModels, Identity-based auth, EF Core data access, automated tests) that later phases build on.
- Learn MVC conventions in depth: routing, model binding, DataAnnotations validation, Razor views, DI.

## 3. Non-goals

- Real money movement, regulatory compliance, or production-grade security (this is not for real financial data).
- Migrating data from the console app's `banking.db` into the web app.
- Rewriting the console app onto the new `Core` library, upgrading its framework, or changing its schema.
- Containerising the web app itself (only the database runs in Docker in Phase 1).
- Building out Phase 2+ backlog items in this iteration.

## 4. Repositories and solution structure

The two apps live in **separate repositories** and share no code.

**Existing repo — `BankingApp`** (console, `net7.0`, SQLite `banking.db`): receives the Phase 0 fixes (§5), then stays frozen.

**New repo — `BankingWeb`:**

```
BankingWeb/
├── BankingWeb.sln
├── docker-compose.yml       SQL Server service only
├── .env.example             template for SA password (real .env is git-ignored)
├── .gitignore               from `dotnet new gitignore`, plus .env and .DS_Store
├── PRD.md                   this document moves here
├── src/
│   ├── BankingWeb.Core/     net10.0 class library — domain models, BankingDbContext (EF Core), CardService
│   └── BankingWeb.Web/      net10.0 ASP.NET Core MVC — controllers, ViewModels, Razor views, Identity + DI setup
└── tests/
    └── BankingWeb.Tests/    net10.0 xUnit — unit tests on Core, integration tests on Web
```

- `Core` has no reference to ASP.NET MVC or `Console`; all business rules live here.
- **Database:** SQL Server (`mcr.microsoft.com/mssql/server`) in Docker via `docker compose up db`, with a named volume so data survives container restarts. The web app runs outside Docker (from the IDE / `dotnet run`) against it. Schema is created and evolved via EF Core migrations.
- **Apple Silicon:** the SQL Server image is amd64-only; Docker Desktop must have *Use Rosetta for x86_64/amd64 emulation* enabled.
- **Secrets:** the SA password is never committed. Docker Compose reads it from `.env`; the web app reads it from `dotnet user-secrets`. `appsettings.json` holds the connection string without the password.

## 5. Phase 0 — console app bug fixes

Do these first, in their own commit. They make the console app a correct reference for porting rules into `CardService`. They involve **no schema changes** to `banking.db`, and nothing else in the console app changes (including the hardcoded connection string and `net7.0` target).

| # | Bug | Fix |
|---|---|---|
| a | `CloseAccount`, `AddIncome` and `Withdraw` use the balance cached at login (`this.Balance`), so they act on stale data | Re-read the balance from the database at the time of each operation |
| b | Transfer checks funds (`TransferCheck`) and updates balances (`CompleteTransfer`) in separate steps; `GetBalance` inside the transfer opens a separate connection | Perform the debit as a conditional `UPDATE card SET balance = balance - @amt WHERE number = @n AND balance >= @amt` inside the same DB transaction as the credit; zero rows affected = insufficient funds, roll back |
| c | `CreateCard` can generate a card number that already exists | Check `CheckCardExists` before inserting; regenerate on collision |
| d | Amount rules differ: income and withdraw accept 0, transfer requires > 0; income/withdraw parse with `en-GB` culture, transfer with `InvariantCulture` | All three require `amount > 0`; all parse with `en-GB` |

Optional housekeeping in the same repo (not a behaviour change): add a `.gitignore` so `bin/`, `obj/`, `.DS_Store` and IDE files stop showing as untracked.

## 6. Phase 1 (MVP) — MVC application

### 6.1 Data model

```
Customer : IdentityUser   (UserName, Email, PasswordHash, PhoneNumber, … from Identity)
  FirstName, LastName, DateOfBirth, Address1, Address2?, City, Postcode, DateCreated
     │ 1
     │ N
Account
  Id, UserId (FK), StatusTypeId (FK), CreatedAt
     │ 1
     │ N
Card
  Id, AccountId (FK), UserId (FK), CardNumber (UNIQUE), AccountNumber (UNIQUE), PinNumber (hash),
  Balance, Limit?, StatusTypeId (FK), CreatedDateTime
     │ 1
     │ N
Transaction
  Id, CardId (FK), Amount, TransactionTypeId (FK), Description?, TransactionDate, BalanceAfter

StatusType       lookup: Active | Inactive
TransactionType  lookup: Deposit | Withdraw | TransferIn | TransferOut
```

- An **Account** is created at registration and groups the customer's cards. Each card carries its own **8-digit account number** (modulus-11 check digit), which is what other customers transfer to.
- Card and account status, and transaction type, are **lookup tables** seeded by EF Core configuration, mirrored by C# enums (`CardStatusEnum`, `TransactionTypeEnum`).

- **Money is stored as `decimal(18,2)`** (pounds, exact), mapped directly from C# `decimal` — no conversion layer. Configure precision explicitly in `OnModelCreating` (`HasPrecision(18, 2)`). Currency is GBP only, formatted with `en-GB`.
- **Card PINs are hashed** with `PasswordHasher<Customer>`. The plaintext PIN is shown exactly once, at card creation, and never again.
- **Cards are soft-deleted** (`StatusTypeId = Inactive`), never removed, so transaction history is preserved.

### 6.2 Authentication and authorization

- ASP.NET Core Identity with EF Core stores, **without the default Identity UI**. Registration and login are hand-written MVC actions calling `UserManager` / `SignInManager`.
- Cookie authentication (Identity's default). Card and transaction controllers are `[Authorize]`; unauthenticated requests redirect to `/Account/Login`.
- Login is **username + password**. Card PINs are not login credentials.
- Password rules: Identity defaults.
- Lockout enabled: 5 failed password attempts locks the account for 5 minutes.
- Email confirmation is not required (`SignIn.RequireConfirmedAccount = false`, the default), so a newly registered customer can be signed in immediately. Phase 1 has no email sender; forgotten password, email confirmation and change password are not in Phase 1 (see §7).
- **Ownership check:** every card action loads the card by `(cardId, currentCustomerId)`. A card that doesn't exist or belongs to another customer returns **404** (not 403, so card existence isn't revealed).
- No long-lived `Card` instance is held across requests; every action re-fetches from the database.

### 6.3 Customer account

| Feature | Requirement |
|---|---|
| Register | `AccountController.Register` GET/POST with `RegisterVM`: Username, Password, ConfirmPassword (`[Compare]`), FirstName, LastName, DateOfBirth, Email (`[EmailAddress]`), PhoneNumber, Address1, Address2 (optional), City, Postcode (UK format). All required fields `[Required]` + `[StringLength]`. On success: create the customer and their **account** (no card), sign the customer in, and redirect to the card list, where they open their first card (§6.4). |
| Login | `AccountController.Login` GET/POST with `LoginViewModel` (Username, Password). Failure and lockout surface as `ModelState` errors. Supports `returnUrl`. |
| Logout | `AccountController.Logout` POST; signs out and redirects home. |

### 6.4 Card management

Routes are card-scoped, e.g. `/Cards/{cardId}/...`.

| Feature | Current console behaviour | MVP requirement |
|---|---|---|
| List my cards | n/a (one card per session) | `CardsController.Index` — the customer's cards with masked number, balance, open/closed status |
| Open a card | `Card.CreateCard()` generates Luhn-valid number + random PIN | `CardsController.Create` POST — generates a card (card number, account number, PIN) on the customer's account; renders the new-card confirmation. Used for the first card after registration and for every card after |
| Card details | Number/PIN printed at creation only | `CardsController.Details` — masked number, balance, status. PIN never displayed |
| Change PIN | `Card.ChangePin()` requires current PIN, new 4-digit PIN | `CardsController.ChangePin` GET/POST with `ChangePinViewModel` (CurrentPin, NewPin, both 4 digits). Current PIN verified against `PinHash` |
| Close card | `Card.CloseAccount()` requires zero balance, deletes row | `CardsController.Close` POST — blocked with a validation message unless the (freshly read) balance is zero; sets `IsClosed` |

- **Masked format:** last 4 digits only — `**** **** **** 1859`.
- **Card number generation:** unchanged — prefix `400000` + 9 random digits + Luhn check digit. **Account numbers** are 8 digits with a modulus-11 check digit. Both have `UNIQUE` indexes; on a collision, regenerate (up to 10 attempts).
- **Showing a new PIN (Open a card):** the POST action renders the confirmation view directly (no redirect, no `TempData`, no query string) with `Cache-Control: no-store`. The PIN is never stored in the browser, and the page removes it from view after 60 seconds. A browser refresh may re-submit and create an extra empty card; this is accepted.
- **Closed cards** are read-only: they appear in the card list and their history is viewable, but deposits, withdrawals, transfers out, PIN changes, and transfers *to* them are refused.

### 6.5 Transactions

| Feature | Current console behaviour | MVP requirement |
|---|---|---|
| View balance | `Card.GetUserBalance()` | Shown on card list and details |
| Add income | `Card.AddIncome()` | `TransactionsController.Deposit` POST with `AmountViewModel` |
| Withdraw | `Card.Withdraw()` — blocks if amount > balance | `TransactionsController.Withdraw` POST with `AmountViewModel`; insufficient funds surfaced via `ModelState` |
| Transfer | `Card.Transfer()` — 16 digits, Luhn check, not self, target exists, sufficient funds | `TransactionsController.Transfer` POST with `TransferVM` (RecipientAccount — the target card's 8-digit **account number**, Amount). Target may be any active card, including the customer's own other cards or another customer's. Not self, both cards active, sufficient funds. All validation failures returned via `ModelState` |
| Transaction history | `Card.TransactionHistory()` — date, type, amount, resulting balance | `TransactionsController.History` GET — list view, **newest first** (deliberate change from the console) |

- **Amount rule** (all three operations): `Amount > 0`, at most 2 decimal places.
- Success messages use `TempData` + Post/Redirect/Get back to card details.

### 6.6 Behavioural fixes in the web app

The Phase 0 fixes (a–d) apply to `CardService`, adapted to EF Core, plus one more:

- **(a)** All balance checks use the balance read inside the same operation.
- **(b)** Transfers and withdrawals debit via a conditional update (`ExecuteUpdateAsync` with `Where(c => c.Balance >= amount)`) inside a DB transaction; zero rows affected = insufficient funds, roll back.
- **(c)** `UNIQUE` index on `Card.Number`, plus regeneration on collision.
- **(d)** Single amount rule (§6.5).
- **(e)** Soft delete via `StatusTypeId = Inactive` (§6.4).

### 6.7 Technical requirements

- Business logic lives in `CardService` (behind `ICardService`) in `Core`, injected via DI — never `new`'d in controllers.
- Services return result values (e.g. success/failure with an error reason), never write to `Console`. Controllers decide how to surface results (`ModelState` error or `TempData` success message).
- Input validation uses DataAnnotations on ViewModels + `ModelState.IsValid`; no manual parsing/try-catch.
- All state-changing actions are POST with antiforgery validation (MVC tag-helper default).
- Provider: `Microsoft.EntityFrameworkCore.SqlServer`. Connection string in `appsettings.json` (no password), password from user-secrets (§4). Schema managed by EF Core migrations.

### 6.8 Acceptance criteria (tests)

Integration tests run against **real SQL Server via Testcontainers** (`Testcontainers.MsSql`, image `mcr.microsoft.com/mssql/server:2022-latest`): one throwaway container per test run, shared by every class in the `Database` xUnit collection, migrated at start-up and reset between tests. Docker must be running to execute them. Service tests use in-memory SQLite for speed; tests whose result depends on SQL Server behaviour (transactions, locking, `decimal`) belong in the integration suite.

**Pure unit tests** (no database):
- Luhn check digit calculation and validation
- Generated card numbers are 16 digits, prefixed `400000`, Luhn-valid
- Amount rule: 0, negative and 3-decimal-place amounts rejected

**Service tests** (`CardService` against Testcontainers SQL Server):
- One test per fix (a)–(e), e.g. transfer with insufficient funds changes neither balance; closing a card with non-zero balance is refused; closed cards reject transfers in; duplicate card number rejected by the unique index
- Money round-trip: £12.34 stored and read back as exactly 12.34m

**Integration tests** (`WebApplicationFactory` against Testcontainers SQL Server):
- Unauthenticated request to a card action redirects to login
- Customer A requesting customer B's card gets 404
- 5 failed logins lock the account

### 6.9 Order of work

1. Phase 0 console fixes (§5), in the existing repo
2. Create the `BankingWeb` repo: solution, projects, `.gitignore`, `docker-compose.yml`, user-secrets; confirm SQL Server starts
3. `Core` + `Tests`: domain models, `BankingDbContext`, migrations, `CardService`, unit and service tests
4. `Web`: Identity setup, Register/Login/Logout, card and transaction controllers and views, integration tests

## 6A. Phase 2 — Card limits and blocking

### 6A.1 Data model

- `Card.Limit` becomes **non-nullable** `decimal(18,2)`, default **£100**. A migration backfills existing `NULL` limits to 100.
- `Card.IsBlocked` (`bool`, default `false`) is independent of `StatusTypeId`: blocked and closed are separate concepts, so no `Blocked` status row is added.

### 6A.2 Rules

- **Limit** is a **per-transaction cap** on money leaving a card (withdrawals and outgoing transfers). An amount equal to the limit is allowed; above it is refused with `LimitExceeded`. Deposits and incoming transfers are not limited.
- The customer sets their own limit: **£1 – £10,000**, at most 2 decimal places, via `CardLimitVM` with `[Range]`. Changing the limit is allowed on any Active card, including a blocked one.
- **Blocking** is a reversible, customer-initiated freeze on outgoing money: withdrawals and outgoing transfers are refused with `CardBlocked`. Deposits, incoming transfers, Change PIN, Close and history still work (refusing incoming transfers would reveal the block to other customers).
- Block/Unblock apply to **Active cards only**; on a closed card they return `CardInactive`. Blocking an already-blocked card (or unblocking an unblocked one) is a no-op success.
- **Check order** for withdrawals and transfers: not found → card inactive → card blocked → over limit → insufficient funds.

### 6A.3 Controllers and views

| Feature | Requirement |
|---|---|
| Block / Unblock | `CardsController.Block` / `Unblock` POST (antiforgery), ownership check → 404; PRG back to Details with a `TempData` success message. Shown as a single toggle button on Details |
| Update limit | `CardsController.UpdateLimit` POST with `CardLimitVM`; inline form on Details; validation errors via `ModelState` |
| Details | Shows the current limit and a "Blocked" badge when blocked |
| Card list | Shows a "Blocked" badge next to open/closed status |
| Errors | `CardBlocked` → "This card is blocked. Unblock it to make payments."; `LimitExceeded` → "This exceeds your card limit of £X". Surfaced as `ModelState` errors on Withdraw and Transfer |

### 6A.4 Acceptance criteria (tests)

**Service tests:**
- Blocked card refuses withdrawal and outgoing transfer; still accepts deposit and incoming transfer
- Unblocking restores payments
- Closed card cannot be blocked or unblocked
- Amount equal to the limit succeeds; limit + £0.01 is refused
- Limit range rejects £0.99 and £10,000.01
- Check order: a blocked card with insufficient funds reports `CardBlocked`; an over-limit amount with insufficient funds reports `LimitExceeded`

**Integration tests:**
- Customer A blocking customer B's card gets 404

## 6B. Phase 2 — Edit customer details

**Required fixes to existing code:** the AutoMapper condition for `UpdateDetailsVM` is inverted (only blank strings are copied, so nothing persists); the success redirect omits `id` and hits `Forbid()`; `UpdateDetails` has no view for the invalid-model case; `CustomerDetails.cshtml` shows no fields; `ConfirmEmail`'s error message is copy-pasted from Change PIN.

- **Editable:** FirstName, LastName, Email, PhoneNumber, Address1, Address2, City, Postcode. **Not editable:** UserName, DateOfBirth.
- The edit form is **pre-filled** with current values and saves exactly what is submitted (full replace). Validation matches registration: `[Required]` + `[StringLength]` on required fields, `[EmailAddress]`, UK postcode format. Address2 is optional and can be cleared.
- `ConfirmEmail` is required (and must match) **only when Email differs** from the current email.
- Email changes go through `UserManager.SetEmailAsync` (keeps `NormalizedEmail` in step); an email already used by another customer is rejected via `ModelState`. Other fields are updated via `UserManager.UpdateAsync`.
- The customer is identified from the auth cookie, never from a posted `Id`. On success: PRG to the details page with a `TempData` message.

**Tests:** values actually persist; duplicate email rejected; unchanged email needs no confirmation; changed email needs matching confirmation; Address2 can be cleared; UserName/DateOfBirth cannot be changed by posting them.

## 6C. Phase 2 — Change password

**Required fixes:** `AccountController` change-password actions lack `[Authorize]`; the POST lacks `[ValidateAntiForgeryToken]`; success redirects to a non-existent `PasswordChangedSuccess` action (404).

- `ChangePassword` GET/POST are `[Authorize]`; POST has antiforgery validation.
- `UserManager.ChangePasswordAsync` then `SignInManager.RefreshSignInAsync` — the customer stays signed in.
- Identity's error descriptions are surfaced as `ModelState` errors (not a generic message).
- Success redirects to a working `PasswordChangedSuccess` action/view.

**Tests:** wrong current password rejected; success changes the password and keeps the user signed in; unauthenticated request redirects to login.

## 6D. Phase 2 — Close customer account

**Required fixes:** `CloseAccount` does not `Include` cards (always fails), never calls `SaveChangesAsync`, never sets the Account status, doesn't sign out, and lacks `[Authorize]`/antiforgery.

- Available to the signed-in customer only, via a **confirmation page requiring the current password**, then POST (antiforgery).
- Refused (with a `ModelState` message) unless **every Active card — including blocked cards — has a £0 balance and every savings goal is at £0**. Already-closed cards pass.
- On success, in **one DB transaction**: all cards → Inactive, empty savings goals deleted, Account → Inactive. Then sign out and redirect home.
- The Identity user row is **kept** (history preserved). Login checks for a closed account and refuses with **"This account is closed"**. Reopening is out of scope.

**Tests:** refused with a non-zero card or goal; blocked card with balance refuses closure; success closes all cards and the account atomically; closed customer cannot log in; wrong password refused.

## 6E. Phase 2 — Transaction history filter, search and pagination

**Required fixes:** the controller ignores `page`, so paging links do nothing; `totalPages` is computed after `Take` (always 0 or 1); default order is ascending, contradicting §6.5 (newest first).

- **Filters** (all optional, combinable): transaction type; date range **From/To**, each inclusive of its whole day, validation error if From > To; **free-text search** on Description (case-insensitive `LIKE %term%`, max 100 chars — covers counterparty account numbers in transfer descriptions).
- **Order:** newest first; no sort toggle.
- **Paging:** fixed page size 10; out-of-range page numbers clamp to the nearest valid page; total from a separate `CountAsync`; page links preserve the filters.
- Filter form on the History view; ownership check unchanged (404 for others' cards).

**Tests:** each filter alone and combined; From > To rejected; text search case-insensitive; correct total page count; page clamping; newest first; another customer's card → 404.

## 6F. Phase 2 — Alerts

- **In-app only** (no email; `IEmailSender` stays in Phase 4): a Notifications page and an unread count in the nav.
- **New entity** `Alert`: Id, UserId (FK), CardId (FK), AlertType, Message, CreatedAt, IsRead.
- **Triggers:**
  1. **Low balance** — the balance **crosses** below the card's threshold (fires once on crossing, not on every transaction while below). Threshold is an optional per-card setting (`Card.LowBalanceThreshold`, `decimal(18,2)?`, null = off), edited on card Details.
  2. **Incoming transfer** — always on.
  3. **Refused payment** — withdrawal/transfer refused for `CardBlocked` or `LimitExceeded`. Always on; fires for blocked cards.
- Alerts are created inside `TransactionsService` in the **same DB transaction** as the triggering event. No background jobs.
- Opening the Notifications page marks alerts as read. Alerts are never deleted. Listed newest first, 10 per page.

**Tests:** crossing below threshold creates exactly one alert; staying below creates none; no threshold → no alert; incoming transfer alerts the recipient only; refused payment on a blocked card creates an alert; unread count drops after viewing.

## 6G. Phase 2 — Savings goals and round-up

### Savings goals

- **New entity** `SavingsGoal`: Id, CardId (FK), Name, TargetAmount, CurrentAmount (`decimal(18,2)`), TargetDate?, IsAchieved, CreatedAt. A goal belongs to **one card**, has no account number, and cannot receive outside transfers.
- **New `TransactionType` rows:** `SavingsIn` (card → goal) and `SavingsOut` (goal → its own card).
- **Card → goal:** subject to the card's rules — active, **not blocked**, **within limit**, sufficient funds (conditional debit as §6.6(b)).
- **Goal → card:** only to the goal's own card; no limit check; **allowed when the card is blocked** (incoming money).
- Reaching the target marks the goal **Achieved**; it still accepts deposits.
- A goal **cannot be deleted while it holds money** — withdraw to the card first.
- **Closing a card** is refused unless the card **and all its goals** are at £0; empty goals are deleted when the card closes.

### Round-up

- Opt-in **per goal**; at most **one round-up goal per card**.
- Each withdrawal or outgoing transfer rounds up to the next whole £1; the difference moves to the goal as `SavingsIn` in the **same DB transaction**. Exact-pound amounts round up nothing.
- If the card can't cover the round-up, it is **skipped silently** (the main payment still succeeds).
- Round-ups **do not count** toward the card limit.

**Tests:** move in refused when blocked/over limit/insufficient funds; move out allowed when blocked; goal → other card refused; achieved goal still accepts money; non-empty goal cannot be deleted; card with non-empty goal cannot be closed; round-up of £4.30 moves £0.70; round-up skipped when funds insufficient, payment still succeeds; second round-up goal on the same card refused.

## 7. Phased backlog (beyond MVP)

Directional, not committed — each needs its own detail pass (data model changes, acceptance criteria) before implementation.

**Phase 2 — extends the customer/card/transaction model**
- ~~Edit customer details~~ — specified in §6B
- ~~Change password~~ — specified in §6C
- ~~Close customer account~~ — specified in §6D
- ~~Filter/search/paginate transaction history~~ — specified in §6E
- ~~Card limits, block/unblock card~~ — specified in §6A
- Daily cumulative card limit (in addition to the per-transaction limit)
- ~~Alerts/notifications~~ — specified in §6F
- ~~Savings goals, automatic round-up savings~~ — specified in §6G

**Phase 3 — new domains, new tables**
- Loans and credit (application, repayment schedule, credit score)
- Investments (portfolio, buy/sell, performance tracking)
- Bill pay and scheduled/recurring payments
- Currency exchange
- Account linking to external services (PayPal/Zelle)

**Phase 4 — platform/ops concerns (builds on Identity)**
- Roles and permissions, joint/authorized users on a card
- 2FA, security questions, login history/audit trail
- Forgotten password / reset and email confirmation (requires an `IEmailSender` implementation)
- Customer support (dispute reporting, support chat/tickets)
- Containerise the web app (Dockerfile + Compose service) so the whole stack starts with one command

Phase 2 fits the existing schema with small additions; Phase 3 needs new tables per domain; Phase 4 is cross-cutting infrastructure built on Identity.

## 8. Decision log

| # | Decision |
|---|---|
| 1 | Phase 1 includes all console features, including Withdraw, Change PIN and Transaction History. Transaction logging already exists in the console app. |
| 2 | Business rules unchanged except the listed fixes (a)–(e). |
| 3 | ~~Money stored as integer pence~~ — superseded by #13. Existing `banking.db` stores pounds as REAL and is not migrated. |
| 4 | Cookie authentication with `[Authorize]`; per-request re-fetch; PIN change does not sign the user out. |
| 5 | New projects (`Core`/`Web`/`Tests`) on `net10.0`; console app kept, frozen apart from bug fixes; separate databases. Repo/solution location superseded by #12. |
| 6 | Console app gets fixes (a)–(d) only, no schema changes, done first. |
| 7 | PINs hashed; never re-displayed after creation. |
| 8 | New PIN shown once via direct POST render with `no-store`; auto sign-in after registration; card numbers masked to last 4 digits. |
| 9 | Customer entity in Phase 1: registration with personal details, username/password login, multiple cards per customer, closing applies to a card. |
| 10 | ASP.NET Core Identity + EF Core without the default UI, hand-written MVC controllers; lockout enabled in Phase 1. |
| 11 | Card PIN used only for Change PIN; transfers allowed to any open card; 404 for cards owned by other customers. |
| 12 | Web app in its own repo (`BankingWeb`) and solution; console repo gets Phase 0 fixes then freezes. |
| 13 | SQL Server in Docker (DB only in Phase 1); money as `decimal(18,2)`; DB tests via Testcontainers; secrets in `.env` / user-secrets, never in `appsettings.json`. |
| 14 | No email sender in Phase 1: email confirmation not required; change password deferred to Phase 2; forgotten password and email confirmation deferred to Phase 4. |
| 15 | Registration creates the customer and an **Account** but no card; the customer opens their first card from the card list. Supersedes the "first card at registration" part of #8. |
| 16 | Data model adds an `Account` entity between Customer and Card, per-card 8-digit account numbers, and `StatusType` / `TransactionType` lookup tables (replacing `IsClosed` and a string `Type`). |
| 17 | Transfers target a card by its **account number**, not its 16-digit card number. |
| 18 | Transaction history is shown newest first. |
| 19 | New PIN is removed from the confirmation page after 60 seconds. |
| 20 | Card limit is a per-transaction cap on withdrawals and outgoing transfers; daily cumulative limit deferred to the backlog. |
| 21 | Blocking freezes outgoing money only; deposits, incoming transfers, Change PIN, Close and history still work. |
| 22 | Block/unblock is customer-reversible, Active cards only, idempotent; stored as `IsBlocked` bool, not a `StatusType`. |
| 23 | `Limit` is non-nullable, default £100, existing NULLs backfilled; customer-settable £1–£10,000, allowed while blocked. |
| 24 | Payment check order: not found → inactive → blocked → over limit → insufficient funds. |
| 25 | Block/unblock is a toggle on card Details (POST + PRG + TempData); limit edited inline on Details; "Blocked" badge on Details and card list. |
| 26 | Edit details: names, email, phone, address editable; UserName and DateOfBirth not. Pre-filled form, full replace; email via `UserManager` with uniqueness check; ConfirmEmail only when email changes. |
| 27 | Change password: `[Authorize]` + antiforgery, stays signed in, Identity errors surfaced. |
| 28 | Close account: password-confirmed; requires all Active (incl. blocked) cards and all goals at £0; closes cards + Account atomically, signs out; user row kept, login refused with "This account is closed". |
| 29 | History: type, inclusive date range and description text search; newest first; page size 10 with clamping; filters preserved across pages. |
| 30 | Alerts in-app only, created in the same transaction as the trigger; triggers: low-balance crossing (optional per-card threshold), incoming transfer, refused payment. Marked read on view, never deleted. |
| 31 | Savings goals belong to a card (no account number); `SavingsIn`/`SavingsOut` types; moving in obeys blocked/limit/funds, moving out allowed when blocked; non-empty goals block deletion and card closure. |
| 32 | Round-up opt-in per goal, one per card; rounds to next £1 in the same transaction; skipped silently if unaffordable; excluded from the card limit. |

## 9. Open questions

- Maximum number of cards per customer? (Default assumption: no limit.)
- ~~Should transaction history be paginated in Phase 1?~~ — resolved by §6E.
