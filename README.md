# 31. Multi-Tenant CRM (.NET + React)

ASP.NET Core and React TypeScript clone for tenant-scoped CRM data: companies, contacts, deals, ownership, soft deletes, and audit trails.

## What is inside

- Minimal API with tenant context, scoped deal CRUD, stage movement, soft delete, and audit events.
- React pipeline view showing tenant context and deal stages.
- Docs covering tenant isolation, scoped uniqueness, audit trails, and soft-delete behavior.

## Production architecture

- Derive tenant membership from authenticated identity, not request headers.
- Apply tenant scope to every customer-owned query and mutation.
- Store audit events durably with actor, tenant, entity, action, and diff.
- Treat soft delete as a product workflow with restore and purge policies.
