# Adventurers’ Guild implementation plan
## Understanding
Implement the small internal Blazor Server guild application described in `REQUIREMENTS.md` without replacing the existing ASP.NET Core Identity template. Add relational domain persistence, server-enforced Guildmaster mutations, member read-only access, business-rule services, validation/error handling, setup documentation/sample data, and isolated automated tests.

## Existing solution baseline
- One `net10.0` Blazor Web App project (`AdventurersGuild/AdventurersGuild.csproj`) using interactive server components.
- SQL Server LocalDB via `ApplicationDbContext : IdentityDbContext<ApplicationUser>` and an existing Identity migration.
- Template Identity cookies, confirmed accounts, account components, passkeys, antiforgery, revalidating authentication state, and no-op email sender are present.
- `ApplicationUser` has no custom fields; no guild domain entities, services, pages, authorization policies, or test project exist.
- `Routes.razor` currently uses `AuthorizeRouteView`, but the starter pages (`Home`, `Counter`, `Weather`) are not protected individually and there is no guild feature surface yet.

## Assumptions
- `Guildmaster` and `Guild Member` are application roles; the existing Identity schema is retained and extended only through normal EF migrations.
- New registrations remain ordinary authenticated Guild Members and never receive the Guildmaster role automatically.
- Guild data is available only to authenticated users; the public home and Identity account flows remain usable as appropriate for the template.
- Quest status is a finite enum (`Available`, `InProgress`, `Completed`) persisted as a stable string or integer with an explicit conversion.
- Deletion, audit history, external APIs, payments, combat, and inventory remain out of scope.
- SQL Server remains the production/development provider; tests use isolated SQLite databases (or an isolated SQL Server test database if SQLite incompatibilities arise).
- A small service layer is the authoritative mutation boundary; UI/DataAnnotations are supplementary feedback only.

## Approach
Add a domain/data layer with explicit entities, a join entity for the Party–Adventurer many-to-many relationship, constraints and indexes in `ApplicationDbContext`, and a migration that leaves the Identity tables compatible. Use `IDbContextFactory<ApplicationDbContext>` in concrete services to avoid holding a scoped DbContext across interactive server component lifetimes. Centralize assignment, completion, membership, and edit rules in services that load current state, return clear failures, and save atomically.

Keep the template account pages/endpoints and authentication plumbing intact. Add role provisioning and a documented runtime/user-secrets Guildmaster bootstrap mechanism; use `[Authorize]`/policy checks on pages plus explicit server-side Guildmaster checks in every mutation service/endpoint. Add focused Blazor pages/components for list/detail/edit flows and status filtering, with validation summaries and safe user-facing errors. Add unit/service tests for business rules and integration/persistence tests against isolated databases, including role/authorization coverage where practical.

## Requirement-to-component acceptance map
| ID | Planned component(s) | Acceptance check |
| --- | --- | --- |
| FR01 | Protected guild routes/pages; `Authorize` policy; authenticated read services | Anonymous navigation/API/service access is rejected or redirected; an authenticated member can view adventurers, parties, and quests. |
| FR02 | `Adventurer`, `Party`, `PartyMember` entities; guildmaster policy; Adventurer/Party pages and service methods | Guildmaster can create/edit both and add/remove members; member receives 403/denial and persisted data is unchanged. |
| FR03 | `Quest` entity/status; quest service/page/filter UI; guildmaster policy | Guildmaster creates/edits an Available quest; any authenticated user filters by all statuses; non-guildmaster mutation is rejected. |
| FR04 | Assignment service and command UI | Only an eligible party can receive an Available quest; status becomes InProgress in one transaction; invalid assignment leaves both records unchanged. |
| FR05 | Completion service and command UI | Only InProgress quests complete; status becomes Completed and assigned party remains; repeat/invalid completion is rejected without writes. |
| FR06 | `Guildmaster` role/policy and server-side checks in services | New registration has no Guildmaster role; member reads succeed but every mutation is denied even when bypassing UI. |
| FR07 | EF migration, service result/error model, exception/error boundary and validation summaries | Data survives restart; missing IDs and rejected commands show clear messages; failed commands do not partially persist changes. |
| BR01 | Entity validation plus domain/service validation | Blank names/titles, levels outside 1–20/non-integers, and non-positive rewards are rejected both by UI and direct service calls. |
| BR02 | `PartyMember` unique composite key and membership service | A party has at most four distinct members; duplicate adds are harmless/rejected; empty parties can be stored but cannot be assigned. |
| BR03 | Eligibility query/rule in assignment service | Assignment requires 2–4 members and every member level >= quest minimum; boundary levels 1 and 20 work. |
| BR04 | Quest state transition methods/service guards | Only Available→InProgress and InProgress→Completed are accepted; Completed cannot be reassigned or edited. |
| BR05 | Current-state checks in membership/edit services | Membership and member levels cannot change for a party with an InProgress quest; quest eligibility fields cannot change while InProgress. |

## Small buildable milestones
1. **Baseline and domain contract**
   - Record the existing template/auth behavior as a preservation boundary.
   - Add enums, entities, key/value constraints, navigation properties, and a join entity without changing account components.
   - Acceptance: solution builds; domain relationships and validation metadata are reviewable.
2. **Relational persistence**
   - Configure relationships, composite uniqueness, delete behavior, indexes, and status conversion in `ApplicationDbContext`.
   - Add an EF migration for guild tables while preserving the existing Identity migration/provider and add `IDbContextFactory` registration.
   - Acceptance: migration applies to LocalDB; create/read data survives restart; invalid foreign keys/duplicates are rejected.
3. **Authentication, roles, and bootstrap**
   - Preserve template Identity pages, cookies, confirmed-account behavior, passkeys, antiforgery, and password hashing.
   - Seed role names idempotently and add a setup/initializer command or startup setup path that accepts the initial Guildmaster email/password only from runtime input or user secrets; never commit credentials.
   - Acceptance: a registered user is a Member/no role escalation; a provisioned Guildmaster has the role; missing setup secrets fail safely and role seeding is repeatable.
4. **Business services and authorization boundary**
   - Implement read/query services and concrete mutation services using `IDbContextFactory`; define result/failure types or domain exceptions for not-found, validation, forbidden, conflict, and invalid state.
   - Enforce Guildmaster authorization in the service boundary and add transaction/concurrency handling so failed commands do not partially save.
   - Acceptance: direct service calls enforce all FR/BR rules independent of UI; missing records and stale/conflicting updates produce safe failures.
5. **Guildmaster and member UI**
   - Add protected Blazor pages/components for adventurers, parties/membership, quests, filtering, assignment, and completion.
   - Use form model validation for immediate feedback, role-aware controls only as UX, and display service errors without exposing exception details; keep read pages usable by members.
   - Acceptance: end-to-end member read flows and guildmaster mutation flows work; anonymous users are redirected; UI cannot bypass server authorization.
6. **Error handling and operational documentation**
   - Add a consistent not-found/forbidden/error presentation for component operations, structured logging without secrets, and setup/sample-data documentation including migrations, LocalDB configuration, Guildmaster provisioning, and fictional records.
   - Acceptance: expected business failures are clear and non-destructive; unexpected errors use the existing production error boundary/handler; setup can be followed from a clean database.
7. **Automated verification**
   - Add a test project and isolated database fixture; unit-test validators/rules and service tests for all transitions and boundary cases; add persistence tests for relationships/round trips and authorization tests for Member vs Guildmaster.
   - Acceptance: tests run without touching the developer database, cover every requirement/rule in the map, and pass alongside a solution build.

## Key files/areas
- `REQUIREMENTS.md` — authoritative scope and IDs.
- `AdventurersGuild/Data/ApplicationDbContext.cs`, `ApplicationUser.cs`, `Data/Migrations/` — persistence and existing Identity boundary.
- `AdventurersGuild/Program.cs` — provider, Identity, role/bootstrap, factory, and pipeline registrations.
- `AdventurersGuild/Components/Routes.razor`, `Components/Account/**` — authorization routing and template authentication to preserve.
- New `Domain/`, `Services/`, and `Components/Pages/Guild/**` areas — business model, mutation boundary, and UI.
- New test project and solution entry — isolated persistence and rule/authorization coverage.

## Risks, security concerns, and dependencies
- Role checks must not rely on hidden buttons or `AuthorizeView`; every mutation must re-check the authenticated principal and current database state server-side.
- The current `IdentityNoOpEmailSender` does not deliver confirmation mail; local setup must document how confirmed accounts are handled without weakening production confirmation requirements.
- Do not expose connection strings, bootstrap passwords, stack traces, or sensitive Identity data in UI/logs; do not seed a default password.
- State transitions and membership edits can race; use a transaction plus concurrency token/affected-row checks and re-evaluate eligibility immediately before save.
- SQL Server semantics should remain authoritative; test-provider differences may require a separate isolated SQL Server test strategy, especially for relational constraints and transactions.
- `UseMigrationsEndPoint` is development-only; production migration execution and bootstrap should be explicit and controlled.
- Adding role support may require changing Identity registration to `AddRoles<IdentityRole>()` and updating the migration/schema without replacing template account code.
- Existing starter pages may need to be removed from navigation or protected to avoid accidentally presenting non-guild content as guild data; this is a UI scope decision, not a security boundary.

## Steps
1. Establish the baseline and preserve the template authentication boundary.
2. Define the domain entities, relationships, invariants, and validation contracts.
3. Configure EF Core persistence, factory usage, migration, and indexes.
4. Add roles and the runtime/user-secrets Guildmaster provisioning mechanism.
5. Implement authorized business services, state transitions, and error results.
6. Build protected Blazor read and mutation workflows.
7. Add operational documentation and fictional sample-data setup.
8. Add isolated automated tests and validate the solution build.