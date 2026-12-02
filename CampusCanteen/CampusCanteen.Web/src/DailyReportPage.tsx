import { displayDishName } from "./displayDishName";
import { useEffect, useMemo, useState } from "react";
import { getDailyReport, type DailyReport } from "./api/reports";
import ReportBarChart from "./ReportBarChart";

interface DailyReportPageProps {
  accessToken: string;
}

function campusToday(): string {
  const parts = new Intl.DateTimeFormat("en-CA", { year: "numeric", month: "2-digit", day: "2-digit", timeZone: "Europe/Bucharest" }).formatToParts(new Date());
  const part = (type: string) => parts.find((item) => item.type === type)?.value ?? "";
  return `${part("year")}-${part("month")}-${part("day")}`;
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "long", day: "numeric", month: "long", year: "numeric", timeZone: "Europe/Bucharest" }).format(new Date(`${value}T12:00:00`));
}

// Long menus would make a very tall chart, especially on phones; the first rows answer most questions.
const REPORT_PREVIEW = 15;

export default function DailyReportPage({ accessToken }: DailyReportPageProps) {
  const [date, setDate] = useState(campusToday);
  const [report, setReport] = useState<DailyReport | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [view, setView] = useState<"chart" | "table">("chart");
  const [sort, setSort] = useState<"portions" | "name">("portions");
  const [showAll, setShowAll] = useState(false);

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
      const existing = totals.get(row.menuItemId) ?? { name: displayDishName(row.menuItemName), portions: 0 };
      existing.portions += row.portionsSold;
      totals.set(row.menuItemId, existing);
    }
    return [...totals.entries()].map(([id, item]) => ({ id, ...item })).sort((a, b) =>
      sort === "name" ? a.name.localeCompare(b.name, "ro") : b.portions - a.portions || a.name.localeCompare(b.name, "ro"));
  }, [report, sort]);
  // Keep the previous chart on screen (dimmed) while another date loads.
  const firstLoad = loading && report === null;
  const shownItems = showAll ? items : items.slice(0, REPORT_PREVIEW);
  const formatCount = (value: number) => value.toLocaleString("ro-RO");
  const portionsTotal = items.reduce((total, item) => total + item.portions, 0);

  return (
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
          <article><span>Preparatele raportate</span><strong>{firstLoad ? "…" : formatCount(items.length)}</strong></article>
          <article><span>Total porții vândute</span><strong>{firstLoad ? "…" : formatCount(portionsTotal)}</strong></article>
        </div>
        <section className="kitchen-orders-card" aria-labelledby="daily-report-items-title">
          <div className="kitchen-orders-heading"><div><h2 id="daily-report-items-title">Porții per preparat</h2><p>Comenzile anulate nu sunt incluse în raportul real.</p></div><span className="kitchen-live"><i /> {date}</span></div>
          {firstLoad ? <div className="kitchen-empty" role="status">Se încarcă raportul…</div> : items.length === 0 ? (
            <div className="kitchen-empty"><span aria-hidden="true" className="kitchen-empty-icon">▤</span><h3>Nu există vânzări pentru această zi</h3><p>Alege altă dată pentru a vedea raportul zilnic.</p></div>
          ) : <>
            <div className="report-toolbar">
              <div className="report-segmented" role="group" aria-label="Mod de afișare">
                <button type="button" aria-pressed={view === "chart"} onClick={() => setView("chart")}>Grafic</button>
                <button type="button" aria-pressed={view === "table"} onClick={() => setView("table")}>Tabel</button>
              </div>
              <div className="report-segmented" role="group" aria-label="Ordonare">
                <button type="button" aria-pressed={sort === "portions"} onClick={() => setSort("portions")}>După porții</button>
                <button type="button" aria-pressed={sort === "name"} onClick={() => setSort("name")}>Alfabetic</button>
              </div>
            </div>
            {view === "chart" ? <ReportBarChart items={shownItems} total={portionsTotal} dimmed={loading} /> : (
              <div className="forecast-table-wrap" style={{ opacity: loading ? 0.5 : 1 }}><table className="forecast-table"><thead><tr><th>Preparat</th><th>Porții vândute</th><th>Din total</th></tr></thead><tbody>{shownItems.map((item) => <tr key={item.id}><th scope="row">{item.name}</th><td><strong>{formatCount(item.portions)}</strong></td><td>{portionsTotal > 0 ? `${((item.portions / portionsTotal) * 100).toLocaleString("ro-RO", { maximumFractionDigits: 1 })}%` : "–"}</td></tr>)}</tbody></table></div>
            )}
            {items.length > REPORT_PREVIEW && (
              <button type="button" className="kitchen-show-all report-show-all" aria-expanded={showAll} onClick={() => setShowAll((current) => !current)}>
                {showAll ? `Arată doar primele ${REPORT_PREVIEW}` : `Arată toate cele ${items.length} preparate`}
              </button>
            )}
          </>}
        </section>
      </section>
  );
}
