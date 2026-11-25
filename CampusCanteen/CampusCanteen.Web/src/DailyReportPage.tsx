import { useEffect, useMemo, useState } from "react";
import { getDailyReport, type DailyReport } from "./api/reports";

interface DailyReportPageProps {
  accessToken: string;
  onBackToMenu: () => void;
}

function campusToday(): string {
  const parts = new Intl.DateTimeFormat("en-CA", { year: "numeric", month: "2-digit", day: "2-digit", timeZone: "Europe/Bucharest" }).formatToParts(new Date());
  const part = (type: string) => parts.find((item) => item.type === type)?.value ?? "";
  return `${part("year")}-${part("month")}-${part("day")}`;
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "long", day: "numeric", month: "long", year: "numeric", timeZone: "Europe/Bucharest" }).format(new Date(`${value}T12:00:00`));
}

export default function DailyReportPage({ accessToken, onBackToMenu }: DailyReportPageProps) {
  const [date, setDate] = useState(campusToday);
  const [report, setReport] = useState<DailyReport | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError("");
    getDailyReport(accessToken, date)
      .then((result) => { if (active) setReport(result); })
      .catch((reason: unknown) => { if (active) { setReport(null); setError(reason instanceof Error ? reason.message : "Raportul nu a putut fi încărcat."); } })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, date]);

  const items = useMemo(() => {
    const totals = new Map<string, { name: string; portions: number }>();
    for (const row of report?.items ?? []) {
      const existing = totals.get(row.menuItemId) ?? { name: row.menuItemName, portions: 0 };
      existing.portions += row.portionsSold;
      totals.set(row.menuItemId, existing);
    }
    return [...totals.entries()].map(([id, item]) => ({ id, ...item })).sort((a, b) => b.portions - a.portions);
  }, [report]);
  const portionsTotal = items.reduce((total, item) => total + item.portions, 0);

  return (
    <main className="daily-report-page">
      <header className="kitchen-header">
        <a className="brand" href="#meniu" onClick={(event) => { event.preventDefault(); onBackToMenu(); }}>
          <span aria-hidden="true" className="brand-mark">🍽</span><span>Cantina Campus</span>
        </a>
        <button className="account-button" onClick={onBackToMenu} type="button">← Înapoi la meniu</button>
      </header>
      <section className="daily-report-content" aria-labelledby="daily-report-title">
        <div className="kitchen-eyebrow">RAPORTARE · DATE REALE</div>
        <div className="daily-report-heading">
          <div><h1 id="daily-report-title">Raport zilnic</h1><p>Porții vândute pentru fiecare preparat.</p></div>
          <label className="kitchen-select-label" htmlFor="report-date">Alege data
            <input id="report-date" type="date" value={date} onChange={(event) => setDate(event.target.value)} />
          </label>
        </div>
        <p className="kitchen-date-label">{formatDate(date)}</p>
        {error && <div className="kitchen-error" role="alert">{error}</div>}
        <div className="daily-report-summary">
          <article><span>Preparatele raportate</span><strong>{loading ? "…" : items.length}</strong></article>
          <article><span>Total porții vândute</span><strong>{loading ? "…" : portionsTotal}</strong></article>
        </div>
        <section className="kitchen-orders-card" aria-labelledby="daily-report-items-title">
          <div className="kitchen-orders-heading"><div><h2 id="daily-report-items-title">Porții per preparat</h2><p>Comenzile anulate nu sunt incluse în raportul real.</p></div><span className="kitchen-live"><i /> {date}</span></div>
          {loading ? <div className="kitchen-empty" role="status">Se încarcă raportul…</div> : items.length === 0 ? (
            <div className="kitchen-empty"><span aria-hidden="true" className="kitchen-empty-icon">▤</span><h3>Nu există vânzări pentru această zi</h3><p>Alege altă dată pentru a vedea raportul zilnic.</p></div>
          ) : <div className="forecast-table-wrap"><table className="forecast-table"><thead><tr><th>Preparat</th><th>Porții vândute</th></tr></thead><tbody>{items.map((item) => <tr key={item.id}><th scope="row">{item.name}</th><td><strong>{item.portions}</strong></td></tr>)}</tbody></table></div>}
        </section>
      </section>
    </main>
  );
}
