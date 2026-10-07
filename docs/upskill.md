# Multi-Tenant CRM (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `31-multi-tenant-crm` ([elirc/newcodex3-31-multi-tenant-crm](https://github.com/elirc/newcodex3-31-multi-tenant-crm)). The whole server is [Program.cs](../server/Program.cs) (70 lines). Read it top to bottom, then use this guide. Nothing was run with `dotnet`; framework-default behaviour is marked **(verify)**.

## What Is Actually Here

- Deals ([L6-L11](../server/Program.cs#L6-L11)): `deal-1` and `deal-2` for `tenant-acme`, `deal-3` ("Hidden tenant deal") for `tenant-other`.
- `audit` is a `List<AuditEvent>` ([L12](../server/Program.cs#L12)); events get a GUID id, the tenant, a hard-coded actor `user-demo`, action, entity, entity id, a diff object, and a timestamp ([L55](../server/Program.cs#L55)).
- `Tenant(request)` ([L54](../server/Program.cs#L54)) reads the first `x-tenant-id` header value, or `tenant-acme` if there is none.
- `Deal` is a class so `Stage` and `DeletedAt` can be mutated ([L57-L66](../server/Program.cs#L57-L66)); stages are `Lead`, `Qualified`, `Proposal`, `Won`, `Lost` ([L70](../server/Program.cs#L70)).

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/deals` | [L14-L18](../server/Program.cs#L14-L18) | Caller's tenant, not deleted |
| `POST /api/deals` | [L20-L27](../server/Program.cs#L20-L27) | Create in caller's tenant as `Lead`; audit `deal.created` with title and amount |
| `PATCH /api/deals/{dealId}/stage` | [L29-L38](../server/Program.cs#L29-L38) | Live deal in caller's tenant, else 404; audit previous and next |
| `DELETE /api/deals/{dealId}` | [L40-L48](../server/Program.cs#L40-L48) | Live deal in caller's tenant, else 404; set `DeletedAt`; audit `deal.deleted` |
| `GET /api/audit` | [L50](../server/Program.cs#L50) | Audit events for the caller's tenant only |

## Trace: Isolation In Practice

1. `GET /api/deals` with no headers returns `deal-1` and `deal-2`. With `x-tenant-id: tenant-other` it returns only "Hidden tenant deal".
2. `PATCH /api/deals/deal-3/stage` from `tenant-acme` is a 404 ([L32-L33](../server/Program.cs#L32-L33)): the lookup requires the same tenant and no `DeletedAt`, so another tenant's deal is indistinguishable from a missing one.
3. `DELETE /api/deals/deal-1` sets `DeletedAt` and writes `deal.deleted` ([L45-L46](../server/Program.cs#L45-L46)). A second `DELETE` and any later `PATCH` are 404s, because both lookups exclude deleted deals ([L32](../server/Program.cs#L32), [L43](../server/Program.cs#L43)).
4. `GET /api/audit` from `tenant-acme` shows only `tenant-acme` events ([L50](../server/Program.cs#L50)).

All four steps were reproduced by porting the handlers to JavaScript (Exercise 3).

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Tenant source | `x-tenant-id` header, default `tenant-acme` | Same |
| Actor in audit | `x-user-id` header, default `user-1` | Hard-coded `user-demo` |
| Seed | Two deals, one tenant | Three deals, two tenants |
| Audit read | **All tenants** | Caller's tenant |
| Create diff | The live deal object (later edits rewrite it) | A new anonymous object with title and amount (a snapshot) |
| Delete | Not audited; repeatable | Audited; second delete is 404 |
| Stage change on a deleted deal | Allowed | 404 |
| Input validation | zod: title of 3+ characters, positive integer amount | None |
| Errors | Express default handler (HTML 500) | Framework binding errors |
| Persistence design | Unused Prisma schema with companies, contacts, members | None |
| Typecheck | Expected to fail (undeclared `req.tenantId`/`req.user`) | Compiles as far as can be read (not run) |

On isolation behaviour this twin is ahead: it fixes the TS app's audit leak, mutable audit history, and deleted-deal edits. The TS app is ahead on input validation and on having a schema to discuss.

## Findings Worth Discussing

1. **Tenant from a header, with no membership check.** [L54](../server/Program.cs#L54). Any caller can read and modify any tenant by changing one header. A header that is present but empty is expected to yield `""` as the tenant rather than the default **(verify)**, which silently creates an "empty" tenant.
2. **The audit actor is fake.** Every event says `user-demo` ([L55](../server/Program.cs#L55)), so the log answers "what" and "where" but never "who".
3. **No input validation.** Empty titles, negative amounts, and arbitrary owners are accepted ([L20-L27](../server/Program.cs#L20-L27)); verified with the port. Use data annotations with an endpoint filter, or explicit checks returning `Results.ValidationProblem`.
4. **Enum binding.** `MoveDeal(DealStage Stage)` ([L69](../server/Program.cs#L69)) expects a number unless a `JsonStringEnumConverter` is configured, so `{ "stage": "Won" }` is expected to fail binding with 400 while `{ "stage": 3 }` works, and System.Text.Json also accepts out-of-range numbers such as `99` as an undefined enum value **(verify both)**. Validate with `Enum.IsDefined`.
5. **Stage rules are absent.** Any transition is allowed, including reopening `Won` or `Lost` deals.
6. **Sequential global ids.** `deal-{Count + 1}` ([L23](../server/Program.cs#L23)) reveals the total number of deals across all tenants (the first new deal is `deal-4` whichever tenant creates it), and concurrent creates can collide on an unsynchronized `List<T>`.
7. **No restore or purge.** Soft-deleted deals stay forever and cannot be brought back.

## Exercises

Each **Check** runs with `grep` or plain Node; no `dotnet` needed.

1. **Count endpoints.** **Check:** `grep -c "app.Map" server/Program.cs` prints `5`.

2. **Every tenant filter.** **Check:** `grep -n "Tenant(request)" server/Program.cs` prints lines 16, 22, 31, 42, and 50; every endpoint resolves the tenant, unlike the TS twin's audit route.

3. **Port the handlers and verify isolation.** Build `makeApp()` with the three seed deals and functions `list`, `create`, `move`, `remove`, and `audit`, each taking a headers object first and applying the same filters as [L17](../server/Program.cs#L17), [L32](../server/Program.cs#L32), [L43](../server/Program.cs#L43), and [L50](../server/Program.cs#L50).
   **Check:** with `node --test`: `list({}).length === 2`; `list({ "x-tenant-id": "tenant-other" })[0].title === "Hidden tenant deal"`; after a `tenant-other` create, `audit({}).length === 0`; `remove({}, "deal-1")` returns 204, then a second `remove` and `move({}, "deal-1", "Won")` both return 404, and `audit({})` lists only `deal.deleted`.

4. **Snapshot vs reference.** **Check:** in your port, a created deal's audit `diff` stays `{ Title, AmountCents }` after `move(...)` to `Won`. Compare with the TS twin's Exercise 7, where the stored diff changes.

5. **Add a real actor.** Goal: fix Finding 2.
   **Check:** your change reads the user from `HttpContext.User` (after `AddAuthentication`) or, as an interim step, from a header, passes it into `Audit(...)`, and the hard-coded string `user-demo` no longer appears in `Program.cs`.

6. **Membership-based tenant resolution.** **Check:** your design keeps a `Members` list of `(UserId, TenantId, Role)`, makes `Tenant(request)` return 403 when the requested tenant is not one of the user's, and never falls back to a default tenant for an authenticated user with several memberships.

7. **Global query filters.** Goal: sketch the EF Core version.
   **Check:** your `DbContext` has `modelBuilder.Entity<Deal>().HasQueryFilter(d => d.TenantId == _tenant.Id && d.DeletedAt == null)`, you name the one method (`IgnoreQueryFilters()`) that bypasses it and where it may be used (admin restore), and you add one integration test per endpoint proving `tenant-other` data never appears for `tenant-acme`.

## Interview Prompts Grounded In This Code

- How do you prove a tenant cannot read another tenant's data? Walk through Exercise 3, then explain why a test per endpoint matters (the TS twin's audit route is the counterexample).
- Why does an audit `diff` need to be a snapshot? Contrast [L25](../server/Program.cs#L25) with the TS twin.
- What changes when the tenant comes from a signed token claim instead of a header?
- Soft delete here blocks edits and double deletes. What else would a production design need (restore, purge, unique constraints that ignore deleted rows)?

## Verification Notes

Refined on 2026-10-06. Line references were read from source. The isolation trace, Findings 3 and 6, and Exercises 3 and 4 were checked by porting the handlers to JavaScript (`node --test`, 4 tests passing). The Exercise 1 and 2 greps were run. `dotnet` was not run; **(verify)** items describe expected framework behaviour.
