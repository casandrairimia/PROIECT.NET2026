import { useEffect, useState } from "react";
import {
  availableModels,
  ForecastError,
  getForecast,
  getForecastMenuItems,
  type ConcreteForecastModel,
  type DemandForecast,
  type ForecastMenuItem,
  type ForecastModel,
} from "./api/forecast";
import ForecastChart from "./ForecastChart";

interface ForecastPageProps {
  accessToken: string;
}

const MODEL_STORAGE_KEY = "campuscanteen.forecastModel";

const modelOptions: Array<{ value: ForecastModel; label: string; hint: string }> = [
  { value: "auto", label: "Automat", hint: "Backend-ul alege modelul cu eroarea cea mai mică pe ultimele zile." },
  { value: "fourWeekAverage", label: "Medie 4 săptămâni", hint: "Media aceleiași zile din ultimele 4 săptămâni." },
  { value: "seasonalNaive", label: "Sezonier naiv", hint: "Repetă valoarea din aceeași zi a săptămânii trecute." },
  { value: "ssa", label: "SSA", hint: "Analiză spectrală a seriei; dă și un interval estimat. Cere minim 60 de zile de istoric." },
];

const modelNames: Record<string, string> = {
  fourWeekAverage: "Medie 4 săptămâni",
  seasonalNaive: "Sezonier naiv",
  ssa: "SSA",
};

function isForecastModel(value: string | null): value is ForecastModel {
  return modelOptions.some((option) => option.value === value);
}

// The chosen model is a per-viewer preference; the page works the same without storage.
function readStoredModel(): ForecastModel {
  try {
    const stored = window.localStorage.getItem(MODEL_STORAGE_KEY);
    return isForecastModel(stored) ? stored : "auto";
  } catch {
    return "auto";
  }
}

function storeModel(model: ForecastModel) {
  try { window.localStorage.setItem(MODEL_STORAGE_KEY, model); } catch { /* Preference only. */ }
}

function selectionBasisText(forecast: DemandForecast, requested: ForecastModel): string {
  if (requested !== "auto") return "Model ales manual.";
  if (forecast.selectionBasis.startsWith("Lowest MAE"))
    return `Ales automat: eroarea medie (MAE) cea mai mică pe ${forecast.validationCommonDays} zile recente comune de validare.`;
  return "Ales automat prin regula de rezervă: nu există destule zile de validare pentru o comparație corectă.";
}

function forecastErrorText(reason: unknown, model: ForecastModel): string {
  if (!(reason instanceof ForecastError)) return "Forecastul nu a putut fi încărcat.";
  if (reason.status === 422 && reason.message.includes("requested model"))
    return `Modelul „${modelNames[model] ?? model}” nu poate estima toate cele 5 zile cu istoricul existent. Alege alt model.`;
  if (reason.status === 0) return "Serverul nu a putut fi contactat.";
  if (reason.status === 401) return "Sesiunea a expirat. Autentifică-te din nou.";
  if (reason.status === 403) return "Contul tău nu are acces la forecast.";
  return reason.message;
}

function formatDay(value: string): { weekday: string; date: string } {
  const date = new Date(`${value}T12:00:00`);
  return {
    weekday: new Intl.DateTimeFormat("ro-RO", { weekday: "long" }).format(date),
    date: new Intl.DateTimeFormat("ro-RO", { day: "numeric", month: "long" }).format(date),
  };
}

export default function ForecastPage({ accessToken }: ForecastPageProps) {
  const [model, setModel] = useState<ForecastModel>(readStoredModel);
  const [forecast, setForecast] = useState<DemandForecast | null>(null);
  const [forecastModel, setForecastModel] = useState<ForecastModel>(model);
  const [available, setAvailable] = useState<Set<ConcreteForecastModel> | null>(null);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [menuItems, setMenuItems] = useState<ForecastMenuItem[]>([]);
  const [menuItemId, setMenuItemId] = useState("");

  useEffect(() => {
    let active = true;
    getForecastMenuItems(accessToken)
      .then((items) => { if (active) setMenuItems(items); })
      .catch(() => { if (active) setMenuItems([]); });
    return () => { active = false; };
  }, [accessToken]);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError("");
    getForecast(accessToken, model, menuItemId || undefined)
      .then((result) => {
        if (!active) return;
        setForecast(result);
        setForecastModel(model);
        setAvailable(availableModels(result));
      })
      .catch((reason: unknown) => {
        if (!active) return;
        setForecast(null);
        setError(forecastErrorText(reason, model));
      })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [accessToken, model, menuItemId]);

  function chooseModel(next: ForecastModel) {
    setModel(next);
    storeModel(next);
  }

  // Keep the previous forecast on screen (dimmed) while another model loads.
  const firstLoad = loading && forecast === null && !error;
  const selectedMenuItem = menuItems.find((item) => item.id === menuItemId);

  return (
    <section className="forecast-content" aria-labelledby="forecast-title">
        <div className="kitchen-eyebrow">PLANIFICARE · CERERE ESTIMATĂ</div>
        <div className="forecast-heading">
          <div><h1 id="forecast-title">Forecast pentru bucătărie</h1><p>{selectedMenuItem ? `Estimarea cererii pentru ${selectedMenuItem.name}.` : "Estimarea porțiilor pentru următoarele 5 zile lucrătoare."}</p></div>
        </div>

        <div className="forecast-dish-filter">
          <label htmlFor="forecast-menu-item">Preparat</label>
          <select id="forecast-menu-item" value={menuItemId} onChange={(event) => setMenuItemId(event.target.value)} disabled={loading && menuItems.length === 0}>
            <option value="">Toate preparatele · forecast total</option>
            {menuItems.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select>
        </div>

        <fieldset className="forecast-models" disabled={firstLoad}>
          <legend>Model de estimare</legend>
          <div className="forecast-model-options">
            {modelOptions.map((option) => {
              const unavailable = option.value !== "auto" && available !== null && !available.has(option.value);
              return (
                <label key={option.value} className={`forecast-model-option${model === option.value ? " is-selected" : ""}${unavailable ? " is-unavailable" : ""}`}>
                  <input type="radio" name="forecast-model" value={option.value} checked={model === option.value}
                    disabled={unavailable} onChange={() => chooseModel(option.value)} />
                  <span className="forecast-model-label">{option.label}{option.value === "auto" && <em>recomandat</em>}</span>
                  <small>{unavailable ? "Indisponibil: istoric insuficient pentru toate cele 5 zile." : option.hint}</small>
                </label>
              );
            })}
          </div>
        </fieldset>

        {firstLoad && <div className="forecast-message" role="status">Se încarcă estimările…</div>}
        {!loading && error && (
          <div className="forecast-message forecast-error" role="alert">
            <strong>Forecast indisponibil</strong><p>{error}</p>
            <span>Modelele au nevoie de istoric pentru fiecare zi estimată: o săptămână pentru sezonier naiv, mai multe săptămâni pentru medie și 60 de zile pentru SSA.</span>
          </div>
        )}
        {forecast && !error && (
          <div className={loading ? "forecast-results is-loading" : "forecast-results"} aria-busy={loading}>
            <div className="forecast-model-used" role="status">
              <span>Model folosit</span>
              <strong>{modelNames[forecast.selectedModel] ?? forecast.selectedModel}</strong>
              <small>{selectionBasisText(forecast, forecastModel)}</small>
            </div>
            {forecast.source === "real" && forecast.warning && <p className="forecast-warning">{forecast.warning}</p>}
            <ForecastChart days={forecast.selectedPredictions} modelName={modelNames[forecast.selectedModel] ?? forecast.selectedModel} />
            <div className="forecast-table-wrap">
              <table className="forecast-table">
                <thead><tr><th>Ziua</th><th>Data</th><th>Porții estimate</th><th>Interval estimat</th></tr></thead>
                <tbody>{forecast.selectedPredictions.map((day) => {
                  const labels = formatDay(day.date);
                  return <tr key={day.date}><th scope="row">{labels.weekday}</th><td>{labels.date}</td><td><strong>{Math.round(day.predictedPortions)}</strong></td><td>{day.lowerBound == null ? "—" : `${Math.round(day.lowerBound)}–${Math.round(day.upperBound ?? day.lowerBound)} porții`}</td></tr>;
                })}</tbody>
              </table>
            </div>
            {forecastModel === "auto" && forecast.validationScores.length > 0 && (
              <details className="forecast-validation">
                <summary>Cum s-au comparat modelele</summary>
                <div className="forecast-table-wrap">
                  <table className="forecast-table">
                    <thead><tr><th>Model</th><th>MAE pe zile comune</th><th>MAE total</th><th>Acoperire</th></tr></thead>
                    <tbody>{[...forecast.validationScores]
                      .sort((a, b) => (a.maeOnCommonDays ?? Infinity) - (b.maeOnCommonDays ?? Infinity))
                      .map((score) => <tr key={score.model}>
                        <th scope="row">{modelNames[score.model] ?? score.model}{score.model === forecast.selectedModel ? " ✓" : ""}</th>
                        <td><strong>{score.maeOnCommonDays == null ? "—" : score.maeOnCommonDays.toFixed(1)}</strong></td>
                        <td>{score.mae == null ? "—" : score.mae.toFixed(1)}</td>
                        <td>{Math.round(score.coveragePercent)}%</td>
                      </tr>)}</tbody>
                  </table>
                </div>
                <p className="forecast-footnote">MAE = eroarea medie absolută, în porții pe zi; mai mic înseamnă mai precis. Validare pe {forecast.validationCommonDays} zile comune tuturor modelelor.</p>
              </details>
            )}
            <p className="forecast-footnote">Calculat pe baza istoricului {forecast.source === "synthetic" ? "sintetic" : "real"} din {forecast.historyFrom} până la {forecast.historyThrough}. Valorile sunt estimări, rotunjite la porții întregi.</p>
          </div>
        )}
      </section>
  );
}
