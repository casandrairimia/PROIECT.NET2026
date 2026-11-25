import { useEffect, useState } from "react";
import { getFourWeekForecast, type DemandForecast } from "./api/forecast";

interface ForecastPageProps {
  onBackToMenu: () => void;
  accessToken: string;
}

function formatDay(value: string): { weekday: string; date: string } {
  const date = new Date(`${value}T12:00:00`);
  return {
    weekday: new Intl.DateTimeFormat("ro-RO", { weekday: "long" }).format(date),
    date: new Intl.DateTimeFormat("ro-RO", { day: "numeric", month: "long" }).format(date),
  };
}

export default function ForecastPage({ onBackToMenu, accessToken }: ForecastPageProps) {
  const [forecast, setForecast] = useState<DemandForecast | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let active = true;
    getFourWeekForecast(accessToken)
      .then((result) => { if (active) setForecast(result); })
      .catch((reason: unknown) => {
        if (active) setError(reason instanceof Error ? reason.message : "Forecastul nu a putut fi încărcat.");
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken]);

  const maxPortions = Math.max(1, ...(forecast?.selectedPredictions.map((day) => day.predictedPortions) ?? []));

  return (
    <main className="forecast-page">
      <header className="kitchen-header">
        <a className="brand" href="#meniu" onClick={(event) => { event.preventDefault(); onBackToMenu(); }}>
          <span aria-hidden="true" className="brand-mark">🍽</span><span>Cantina Campus</span>
        </a>
        <button className="account-button" onClick={onBackToMenu} type="button">← Înapoi la meniu</button>
      </header>
      <section className="forecast-content" aria-labelledby="forecast-title">
        <div className="kitchen-eyebrow">PLANIFICARE · CERERE ESTIMATĂ</div>
        <div className="forecast-heading">
          <div><h1 id="forecast-title">Forecast pentru bucătărie</h1><p>Estimarea porțiilor pentru următoarele 5 zile lucrătoare.</p></div>
          <span className="forecast-model">Baseline · media ultimelor 4 săptămâni</span>
        </div>

        {loading && <div className="forecast-message" role="status">Se încarcă estimările…</div>}
        {!loading && error && (
          <div className="forecast-message forecast-error" role="alert">
            <strong>Forecast indisponibil</strong><p>{error}</p>
            <span>Modelul are nevoie de cel puțin două observații pentru fiecare zi estimată.</span>
          </div>
        )}
        {!loading && forecast && (
          <>
            {forecast.warning && <p className="forecast-warning">{forecast.warning}</p>}
            <div className="forecast-chart" aria-label="Grafic estimări porții">
              {forecast.selectedPredictions.map((day) => {
                const labels = formatDay(day.date);
                const height = Math.max(8, (day.predictedPortions / maxPortions) * 100);
                return <div className="forecast-bar-column" key={day.date}>
                  <strong>{Math.round(day.predictedPortions)}</strong>
                  <div className="forecast-bar-track"><i style={{ height: `${height}%` }} /></div>
                  <span>{labels.weekday}</span><small>{labels.date}</small>
                </div>;
              })}
            </div>
            <div className="forecast-table-wrap">
              <table className="forecast-table">
                <thead><tr><th>Ziua</th><th>Data</th><th>Porții estimate</th><th>Observații</th></tr></thead>
                <tbody>{forecast.selectedPredictions.map((day) => {
                  const labels = formatDay(day.date);
                  return <tr key={day.date}><th scope="row">{labels.weekday}</th><td>{labels.date}</td><td><strong>{Math.round(day.predictedPortions)}</strong></td><td>{day.lowerBound == null ? "Estimare baseline" : `${Math.round(day.lowerBound)}–${Math.round(day.upperBound ?? day.lowerBound)} porții`}</td></tr>;
                })}</tbody>
              </table>
            </div>
            <p className="forecast-footnote">Calculat pe baza istoricului {forecast.source === "synthetic" ? "sintetic" : "real"} din {forecast.historyFrom} până la {forecast.historyThrough}. Valorile sunt estimări, rotunjite la porții întregi.</p>
          </>
        )}
      </section>
    </main>
  );
}
