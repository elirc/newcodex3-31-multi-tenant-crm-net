const deals = [
  { title: "Northwind rollout", stage: "Qualified", amount: "$84,000" },
  { title: "Contoso expansion", stage: "Proposal", amount: "$31,000" },
  { title: "Fabrikam pilot", stage: "Lead", amount: "$12,500" }
];

export default function App() {
  return (
    <main>
      <header>
        <div><p>Tenant: acme</p><h1>Multi-Tenant CRM</h1></div>
        <strong>Tenant scoped</strong>
      </header>
      <section>
        {["Lead", "Qualified", "Proposal", "Won"].map((stage) => (
          <article key={stage}>
            <h2>{stage}</h2>
            {deals.filter((deal) => deal.stage === stage).map((deal) => (
              <div className="card" key={deal.title}><strong>{deal.title}</strong><span>{deal.amount}</span></div>
            ))}
          </article>
        ))}
      </section>
    </main>
  );
}
