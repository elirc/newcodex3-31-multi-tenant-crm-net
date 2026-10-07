# 31. Multi-Tenant CRM (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the tenant-isolation scaffold in [elirc/newcodex3-31-multi-tenant-crm](https://github.com/elirc/newcodex3-31-multi-tenant-crm): deals scoped to a tenant, stage changes, soft deletes, and a per-tenant audit log.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (70 lines): five endpoints over in-memory lists. The seed has two deals for `tenant-acme` and one "Hidden tenant deal" for `tenant-other`, which makes isolation easy to observe.
- **No packages.** [MultiTenantCrm.Api.csproj](server/MultiTenantCrm.Api.csproj) targets `net8.0` with only the Web SDK: no database, no EF Core, no authentication.
- **Tenant context** comes from the `x-tenant-id` header (default `tenant-acme`); every query filters by it, including the audit list.
- **Soft delete** sets `DeletedAt` and is audited; deleted deals can no longer be moved or deleted again.
- **Companies, contacts, members, restore, and purge are not implemented.** The README of earlier versions described them; this code has deals and audit events only.
- **The React client is a static mock** of a pipeline; it never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package whose `tsconfig.json` extends `../../../tsconfig.base.json` from the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3).

## Production direction (not implemented here)

- Tenant membership derived from authenticated identity, not request headers.
- Tenant scope on every customer-owned query and mutation, ideally with EF Core global query filters and database-level checks.
- Durable audit events with actor, tenant, entity, action, and diff; soft delete with restore and purge policies.

[docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified findings, compares this twin with the TypeScript one (this is the pair where the .NET side gets isolation more right), and gives exercises with Checks that run without `dotnet`.
