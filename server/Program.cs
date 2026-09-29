var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var deals = new List<Deal>
{
    new("deal-1", "tenant-acme", "Northwind rollout", 8400000, DealStage.Qualified, "user-1", null),
    new("deal-2", "tenant-acme", "Contoso expansion", 3100000, DealStage.Proposal, "user-2", null),
    new("deal-3", "tenant-other", "Hidden tenant deal", 9900000, DealStage.Lead, "user-3", null)
};
var audit = new List<AuditEvent>();

app.MapGet("/api/deals", (HttpRequest request) =>
{
    var tenantId = Tenant(request);
    return Results.Ok(deals.Where(deal => deal.TenantId == tenantId && deal.DeletedAt is null));
});

app.MapPost("/api/deals", (HttpRequest request, CreateDeal input) =>
{
    var tenantId = Tenant(request);
    var deal = new Deal($"deal-{deals.Count + 1}", tenantId, input.Title, input.AmountCents, DealStage.Lead, input.OwnerUserId, null);
    deals.Add(deal);
    audit.Add(Audit("deal.created", tenantId, "deal", deal.Id, new { deal.Title, deal.AmountCents }));
    return Results.Created($"/api/deals/{deal.Id}", deal);
});

app.MapPatch("/api/deals/{dealId}/stage", (HttpRequest request, string dealId, MoveDeal input) =>
{
    var tenantId = Tenant(request);
    var deal = deals.FirstOrDefault(item => item.Id == dealId && item.TenantId == tenantId && item.DeletedAt is null);
    if (deal is null) return Results.NotFound();
    var previous = deal.Stage;
    deal.Stage = input.Stage;
    audit.Add(Audit("deal.stage_changed", tenantId, "deal", deal.Id, new { previous, next = input.Stage }));
    return Results.Ok(deal);
});

app.MapDelete("/api/deals/{dealId}", (HttpRequest request, string dealId) =>
{
    var tenantId = Tenant(request);
    var deal = deals.FirstOrDefault(item => item.Id == dealId && item.TenantId == tenantId && item.DeletedAt is null);
    if (deal is null) return Results.NotFound();
    deal.DeletedAt = DateTimeOffset.UtcNow;
    audit.Add(Audit("deal.deleted", tenantId, "deal", deal.Id, new { deal.DeletedAt }));
    return Results.NoContent();
});

app.MapGet("/api/audit", (HttpRequest request) => Results.Ok(audit.Where(item => item.TenantId == Tenant(request))));

app.Run();

static string Tenant(HttpRequest request) => request.Headers["x-tenant-id"].FirstOrDefault() ?? "tenant-acme";
static AuditEvent Audit(string action, string tenantId, string entity, string entityId, object diff) => new($"aud-{Guid.NewGuid():N}", tenantId, "user-demo", action, entity, entityId, diff, DateTimeOffset.UtcNow);

class Deal(string id, string tenantId, string title, int amountCents, DealStage stage, string ownerUserId, DateTimeOffset? deletedAt)
{
    public string Id { get; } = id;
    public string TenantId { get; } = tenantId;
    public string Title { get; } = title;
    public int AmountCents { get; } = amountCents;
    public DealStage Stage { get; set; } = stage;
    public string OwnerUserId { get; } = ownerUserId;
    public DateTimeOffset? DeletedAt { get; set; } = deletedAt;
}
record AuditEvent(string Id, string TenantId, string ActorId, string Action, string Entity, string EntityId, object Diff, DateTimeOffset CreatedAt);
record CreateDeal(string Title, int AmountCents, string OwnerUserId);
record MoveDeal(DealStage Stage);
enum DealStage { Lead, Qualified, Proposal, Won, Lost }
