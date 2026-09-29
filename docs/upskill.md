# Multi-Tenant CRM .NET Upskill Notes

## Core patterns

- Derive tenant access from authenticated membership, then apply tenant scope to every query.
- Include tenant scope in uniqueness rules and indexes.
- Write audit events for deal creation, stage changes, deletes, restores, and imports.
- Treat soft deletes as a full lifecycle with list, restore, purge, and search behavior.

## Production checklist

- Replace header-based tenant context with claims/session membership.
- Add EF Core global query filters carefully, with tests.
- Add tenant isolation integration tests.
- Persist audit events in a durable table.

## Interview prompts

- How do you prove a tenant cannot read another tenant's data?
- Why are global unique constraints often wrong in SaaS?
- What makes soft delete more complicated than a nullable timestamp?
