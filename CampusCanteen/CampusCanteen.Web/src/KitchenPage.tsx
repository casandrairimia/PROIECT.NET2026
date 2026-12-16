import { displayDishName } from "./displayDishName";
import KitchenStockPanel from "./KitchenStockPanel";
import { useEffect, useMemo, useRef, useState } from "react";
import {
  getKitchenData,
  getPickupWindows,
  markKitchenOrder,
  verifyPickupCode,
  confirmPickupCode,
  KitchenActionError,
  type KitchenAction,
  type KitchenData,
  type KitchenOrder,
  type PickupWindow,
  type PickupCodeSummary,
} from "./api/kitchen";

interface KitchenPageProps {
  accessToken: string;
}

function campusToday(): string {
  const parts = new Intl.DateTimeFormat("en-CA", {
    year: "numeric", month: "2-digit", day: "2-digit", timeZone: "Europe/Bucharest",
  }).formatToParts(new Date());
  const part = (type: string) => parts.find((item) => item.type === type)?.value ?? "";
  return `${part("year")}-${part("month")}-${part("day")}`;
}

function formatTime(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { hour: "2-digit", minute: "2-digit", timeZone: "Europe/Bucharest" }).format(new Date(value));
}

const REFRESH_INTERVAL_MS = 20_000;
// Busiest dishes first; the rest stay one tap away so a long menu does not push the orders off screen.
const PORTIONS_PREVIEW = 12;
const SUCCESS_FEEDBACK_MS = 6_000;

interface ActionFeedback {
  orderId: string;
  kind: "success" | "error";
  text: string;
}

const actionSuccess: Record<KitchenAction, string> = {
  ready: "este gata de ridicare",
  "no-show": "a fost marcată ca neprezentat",
};

const actionVerb: Record<KitchenAction, string> = {
  ready: "marcată ca gata",
  "no-show": "marcată ca neprezentat",
};

const actionIdle: Record<KitchenAction, string> = {
  ready: "Comandă gata",
  "no-show": "Marchează neprezentat",
};

function orderLabel(orderId: string): string {
  return orderId.slice(0, 8).toUpperCase();
}

// The API sends refusal reasons in English; known ones get a Romanian explanation.
function refusalReason(reason: unknown): string {
  if (!(reason instanceof KitchenActionError)) return "A apărut o eroare neașteptată. Încearcă din nou.";
  const message = reason.message;
  if (reason.status === 0) return "Serverul nu a putut fi contactat. Verifică conexiunea și încearcă din nou.";
  if (reason.status === 401) return "Sesiunea a expirat. Autentifică-te din nou.";
  if (reason.status === 403) return "Contul tău nu are dreptul să modifice comenzi.";
  if (reason.status === 404) return "Comanda nu mai există.";
  if (reason.status === 409) {
    if (message.includes("no-show only after")) return "Poate fi marcată ca neprezentat doar după ce se termină intervalul de ridicare.";
    if (message.includes("Only a placed order")) return "Statusul ei s-a schimbat între timp. Lista a fost actualizată.";
    return message ? `${message} Lista a fost actualizată.` : "Comanda s-a modificat între timp. Lista a fost actualizată.";
  }
  if (reason.status >= 500) return "Serverul a întâmpinat o eroare. Încearcă din nou.";
  return message || `Cererea a fost refuzată (${reason.status}).`;
}

function formatClock(value: Date): string {
  return new Intl.DateTimeFormat("ro-RO", { hour: "2-digit", minute: "2-digit", second: "2-digit", timeZone: "Europe/Bucharest" }).format(value);
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "long", day: "numeric", month: "long", timeZone: "Europe/Bucharest" }).format(new Date(`${value}T12:00:00`));
}

function statusName(status: number | string): string {
  if (typeof status === "number") return ["Plasată", "Anulată", "Ridicată", "Neprezentat", "Gata de ridicare"][status] ?? "Necunoscut";
  const labels: Record<string, string> = { Placed: "Plasată", Cancelled: "Anulată", PickedUp: "Ridicată", NoShow: "Neprezentat", Ready: "Gata de ridicare" };
  return labels[status] ?? status;
}

function statusKey(status: number | string): string {
  if (typeof status === "number") return ["placed", "cancelled", "picked-up", "no-show", "ready"][status] ?? "unknown";
  return ({ Placed: "placed", Cancelled: "cancelled", PickedUp: "picked-up", NoShow: "no-show", Ready: "ready" } as Record<string, string>)[status] ?? "unknown";
}

type StatusFilter = "all" | "placed" | "ready" | "picked-up" | "no-show" | "cancelled";

const statusFilters: Array<{ key: StatusFilter; label: string }> = [
  { key: "all", label: "Toate" },
  { key: "placed", label: "Plasate" },
  { key: "ready", label: "Gata" },
  { key: "picked-up", label: "Ridicate" },
  { key: "no-show", label: "Neprezentate" },
  { key: "cancelled", label: "Anulate" },
];

export default function KitchenPage({ accessToken }: KitchenPageProps) {
  const [statusFilter, setStatusFilter] = useState<StatusFilter>("all");
  const [showAllPortions, setShowAllPortions] = useState(false);
  const [expanded, setExpanded] = useState<ReadonlySet<string>>(() => new Set());
  const [date, setDate] = useState(campusToday);
  const [windows, setWindows] = useState<PickupWindow[]>([]);
  const [selectedStart, setSelectedStart] = useState("");
  const [data, setData] = useState<KitchenData | null>(null);
  const [loadingWindows, setLoadingWindows] = useState(true);
  const [loadingOrders, setLoadingOrders] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState<{ orderId: string; action: KitchenAction } | null>(null);
  const [feedback, setFeedback] = useState<ActionFeedback | null>(null);
  const [reload, setReload] = useState(0);
  const [refreshing, setRefreshing] = useState(false);
  const [lastUpdated, setLastUpdated] = useState<Date | null>(null);
  const [refreshError, setRefreshError] = useState("");
  const [pickupCode, setPickupCode] = useState("");
  const [pickupSummary, setPickupSummary] = useState<PickupCodeSummary | null>(null);
  const [pickupBusy, setPickupBusy] = useState(false);
  const [pickupError, setPickupError] = useState("");
  const [pickupMessage, setPickupMessage] = useState("");
  const loadedStart = useRef("");
  // True while an orders request is running; the automatic refresh waits for it instead of replacing it.
  const requestInFlight = useRef(false);

  useEffect(() => {
    let active = true;
    setLoadingWindows(true);
    setLoadingOrders(false);
    setError("");
    setData(null);
    setSelectedStart("");
    getPickupWindows(accessToken, date)
      .then((result) => {
        if (!active) return;
        setWindows(result);
        setSelectedStart(result[0]?.startsAt ?? "");
      })
      .catch((reason: unknown) => { if (active) { setWindows([]); setError(reason instanceof Error ? reason.message : "Nu am putut încărca intervalele."); } })
      .finally(() => { if (active) setLoadingWindows(false); });
    return () => { active = false; };
  }, [accessToken, date]);

  useEffect(() => {
    if (!selectedStart) { setData(null); setLastUpdated(null); setRefreshError(""); loadedStart.current = ""; requestInFlight.current = false; return; }
    let active = true;
    requestInFlight.current = true;
    // Same window already on screen: refresh in the background so the table, filters,
    // expanded rows and scroll position stay as they are.
    const background = loadedStart.current === selectedStart;
    if (background) setRefreshing(true);
    else { setLoadingOrders(true); setError(""); setRefreshError(""); setFeedback(null); }
    getKitchenData(accessToken, selectedStart)
      .then((result) => {
        if (!active) return;
        setData(result);
        setLastUpdated(new Date());
        setRefreshError("");
        loadedStart.current = selectedStart;
      })
      .catch((reason: unknown) => {
        if (!active) return;
        const message = reason instanceof Error ? reason.message : "Nu am putut încărca comenzile.";
        if (background) {
          setRefreshError(`Actualizarea automată a eșuat: ${message} Se afișează ultimele date primite.`);
        } else {
          setData(null);
          setLastUpdated(null);
          loadedStart.current = "";
          setError(message);
        }
      })
      // Only the current request clears the flag; a superseded one finishing late must not.
      .finally(() => { if (active) { requestInFlight.current = false; setLoadingOrders(false); setRefreshing(false); } });
    return () => { active = false; };
  }, [accessToken, selectedStart, reload]);

  useEffect(() => {
    if (!selectedStart) return;
    // Skip a tick while the previous request is still running, so a slow server does not
    // get a new request every 20 s and the pending answer is not thrown away.
    const refresh = () => {
      if (document.visibilityState === "visible" && !requestInFlight.current) setReload((current) => current + 1);
    };
    const timer = window.setInterval(refresh, REFRESH_INTERVAL_MS);
    // A hidden tab skips refreshes; catch up as soon as it is visible again.
    document.addEventListener("visibilitychange", refresh);
    return () => {
      window.clearInterval(timer);
      document.removeEventListener("visibilitychange", refresh);
    };
  }, [selectedStart]);

  const orderData = data?.orders.orders;
  const orders = useMemo(() => orderData ?? [], [orderData]);
  const activeOrders = useMemo(() => orders.filter((order) => statusKey(order.status) === "placed"), [orders]);
  const activePortions = activeOrders.reduce((total, order) => total + order.lines.reduce((sum, line) => sum + line.quantity, 0), 0);
  const pickedUpCount = orders.filter((order) => statusKey(order.status) === "picked-up").length;
  const selectedWindow = windows.find((window) => window.startsAt === selectedStart);
  const statusCounts = useMemo(() => {
    const counts: Record<string, number> = { all: orders.length };
    for (const order of orders) {
      const key = statusKey(order.status);
      counts[key] = (counts[key] ?? 0) + 1;
    }
    return counts;
  }, [orders]);
  const portionItems = useMemo(() => {
    const sorted = [...(data?.summary.items ?? [])].sort((a, b) => b.portions - a.portions);
    return showAllPortions ? sorted : sorted.slice(0, PORTIONS_PREVIEW);
  }, [data, showAllPortions]);
  const visibleOrders = statusFilter === "all" ? orders : orders.filter((order) => statusKey(order.status) === statusFilter);

  function toggleExpanded(orderId: string) {
    setExpanded((current) => {
      const next = new Set(current);
      if (next.has(orderId)) next.delete(orderId); else next.add(orderId);
      return next;
    });
  }

  useEffect(() => {
    if (feedback?.kind !== "success") return;
    const timer = window.setTimeout(() => setFeedback(null), SUCCESS_FEEDBACK_MS);
    return () => window.clearTimeout(timer);
  }, [feedback]);

  async function updateStatus(order: KitchenOrder, action: KitchenAction) {
    const label = orderLabel(order.id);
    setBusy({ orderId: order.id, action });
    setFeedback(null);
    try {
      await markKitchenOrder(accessToken, order.id, action);
      setFeedback({ orderId: order.id, kind: "success", text: `Comanda ${label} ${actionSuccess[action]}.` });
      setReload((current) => current + 1);
    } catch (reason) {
      setFeedback({ orderId: order.id, kind: "error", text: `Comanda ${label} nu a putut fi ${actionVerb[action]}. ${refusalReason(reason)}` });
      // The order may have changed meanwhile (another device, cancellation); show its current state.
      if (reason instanceof KitchenActionError && (reason.status === 404 || reason.status === 409)) {
        setReload((current) => current + 1);
      }
    } finally {
      setBusy(null);
    }
  }

  async function verifyCode() {
    setPickupBusy(true); setPickupError(""); setPickupMessage(""); setPickupSummary(null);
    try { setPickupSummary(await verifyPickupCode(accessToken, pickupCode)); }
    catch (reason) { setPickupError(reason instanceof Error ? reason.message : "Codul nu a putut fi verificat."); }
    finally { setPickupBusy(false); }
  }

  async function confirmCode() {
    setPickupBusy(true); setPickupError(""); setPickupMessage("");
    try {
      await confirmPickupCode(accessToken, pickupCode);
      setPickupSummary(null); setPickupCode(""); setPickupMessage("Comanda a fost predată și codul a fost dezactivat.");
      setReload((current) => current + 1);
    } catch (reason) { setPickupError(reason instanceof Error ? reason.message : "Predarea nu a putut fi confirmată."); }
    finally { setPickupBusy(false); }
  }

  return (
    <section className="kitchen-content" aria-labelledby="kitchen-title">
        <div className="kitchen-eyebrow">SPAȚIU PERSONAL · BUCĂTĂRIE</div>
        <div className="kitchen-title-row">
          <div><h1 id="kitchen-title">Panoul bucătăriei</h1><p className="kitchen-subtitle">Comenzile organizate după intervalul de ridicare.</p></div>
          <div className="kitchen-filters">
            <label className="kitchen-select-label" htmlFor="kitchen-date">Data
              <input id="kitchen-date" type="date" value={date} onChange={(event) => setDate(event.target.value)} />
            </label>
            <label className="kitchen-select-label" htmlFor="pickup-window">Interval de ridicare
              <select id="pickup-window" value={selectedStart} onChange={(event) => setSelectedStart(event.target.value)} disabled={loadingWindows || windows.length === 0}>
                {windows.length === 0 && <option value="">Nu există intervale</option>}
                {windows.map((window) => <option key={window.id} value={window.startsAt}>{formatTime(window.startsAt)}–{formatTime(window.endsAt)}</option>)}
              </select>
            </label>
          </div>
        </div>

        {date && <p className="kitchen-date-label">{formatDate(date)}</p>}
        {error && <div className="kitchen-error" role="alert">{error}</div>}
        {refreshError && <div className="kitchen-error" role="alert">{refreshError}</div>}
        <div className="kitchen-summary" aria-label="Sumar comenzi">
          <article><span>Comenzi în interval</span><strong>{loadingOrders ? "…" : orders.length}</strong><small>Include toate statusurile</small></article>
          <article><span>De pregătit</span><strong>{loadingOrders ? "…" : activePortions}</strong><small>Porții din comenzile plasate</small></article>
          <article><span>Ridicate</span><strong>{loadingOrders ? "…" : pickedUpCount}</strong><small>Comenzi predate clientului</small></article>
        </div>

        {date && <KitchenStockPanel key={date} accessToken={accessToken} date={date} />}

        {data && data.summary.items.length > 0 && <section className="kitchen-portions-card" aria-label="Sumar porții pe preparat">
          <h2>Porții pe preparat</h2>
          <div>{portionItems.map((item) => <span key={item.menuItemId}><strong>{displayDishName(item.name)}</strong><b>{item.portions}</b></span>)}</div>
          {data.summary.items.length > PORTIONS_PREVIEW && (
            <button type="button" className="kitchen-show-all" aria-expanded={showAllPortions} onClick={() => setShowAllPortions((current) => !current)}>
              {showAllPortions ? "Arată mai puține" : `Arată toate cele ${data.summary.items.length} preparate`}
            </button>
          )}
        </section>}

        <section className="kitchen-orders-card" aria-labelledby="orders-heading">
          <section className="kitchen-pickup-verify" aria-labelledby="pickup-code-heading">
            <h2 id="pickup-code-heading">Verifică ridicarea</h2>
            <p>Introdu codul de 9 cifre primit de student.</p>
            <div className="kitchen-pickup-form">
              <label htmlFor="pickup-code">Cod de ridicare</label>
              <input id="pickup-code" inputMode="numeric" autoComplete="off" maxLength={9} value={pickupCode}
                onChange={(event) => { setPickupCode(event.target.value.replace(/\D/g, "")); setPickupSummary(null); }} />
              <button type="button" onClick={() => void verifyCode()} disabled={pickupBusy || pickupCode.length !== 9}>
                {pickupBusy ? "Se verifică…" : "Verifică"}
              </button>
            </div>
            {pickupError && <p role="alert" className="kitchen-error">{pickupError}</p>}
            {pickupMessage && <p role="status">{pickupMessage}</p>}
            {pickupSummary && <div className="kitchen-pickup-summary">
              <p>Comanda <strong>{pickupSummary.orderReference}</strong> · {formatTime(pickupSummary.pickupStartsAt)}–{formatTime(pickupSummary.pickupEndsAt)}</p>
              <ul>{pickupSummary.items.map((item, index) => <li key={`${item.name}-${index}`}>{displayDishName(item.name)} × {item.quantity}</li>)}</ul>
              <p>Total: <strong>{new Intl.NumberFormat("ro-RO", { style: "currency", currency: "RON" }).format(pickupSummary.totalPrice)}</strong></p>
              <button type="button" onClick={() => void confirmCode()} disabled={pickupBusy}>Confirmă predarea</button>
            </div>}
          </section>
          <div className="kitchen-orders-heading">
            <div><h2 id="orders-heading">Comenzi</h2><p>{selectedWindow ? `${formatTime(selectedWindow.startsAt)}–${formatTime(selectedWindow.endsAt)}` : "Alege un interval de ridicare"}</p></div>
            <div className="kitchen-refresh">
              <span className={`kitchen-live${refreshing ? " is-refreshing" : ""}`} role="status" aria-live="polite">
                <i />
                {refreshing ? "Se actualizează…" : lastUpdated ? `Ultima actualizare: ${formatClock(lastUpdated)}` : "Nicio actualizare încă"}
              </span>
              <button type="button" className="kitchen-refresh-button" onClick={() => setReload((current) => current + 1)}
                disabled={!selectedStart || loadingOrders || refreshing}>Actualizează acum</button>
            </div>
          </div>
          <div className="kitchen-feedback-region" aria-live="polite">
            {feedback && <div className={`kitchen-feedback is-${feedback.kind}`} role={feedback.kind === "error" ? "alert" : "status"}>
              <span aria-hidden="true">{feedback.kind === "success" ? "✓" : "!"}</span>
              <p>{feedback.text}</p>
              <button type="button" onClick={() => setFeedback(null)} aria-label="Închide mesajul">×</button>
            </div>}
          </div>
          {loadingWindows || loadingOrders ? <div className="kitchen-empty" role="status">Se încarcă comenzile…</div> : orders.length === 0 ? (
            <div className="kitchen-empty"><span aria-hidden="true" className="kitchen-empty-icon">⌑</span><h3>Nu sunt comenzi în acest interval</h3><p>Alege alt interval sau altă dată.</p></div>
          ) : (
            <>
            <div className="kitchen-status-filters" role="group" aria-label="Filtrează după status">
              {statusFilters.map((filter) => (
                <button key={filter.key} type="button" aria-pressed={statusFilter === filter.key}
                  className={`kitchen-filter-chip${statusFilter === filter.key ? " is-active" : ""}`}
                  onClick={() => setStatusFilter(filter.key)}>
                  {filter.label} <span>{statusCounts[filter.key] ?? 0}</span>
                </button>
              ))}
            </div>
            {visibleOrders.length === 0 ? (
              <div className="kitchen-empty kitchen-empty-compact"><h3>Nicio comandă cu acest status</h3><p>Alege alt filtru.</p></div>
            ) : (
            <div className="kitchen-table-wrap">
            <table className="kitchen-order-table">
              <thead>
                <tr>
                  <th scope="col">Comanda</th>
                  <th scope="col">Ora</th>
                  <th scope="col" className="kitchen-col-dishes">Preparate</th>
                  <th scope="col" className="kitchen-col-num">Porții</th>
                  <th scope="col">Status</th>
                </tr>
              </thead>
              {visibleOrders.map((order) => {
                const key = statusKey(order.status);
                const canUpdate = key === "placed" || key === "ready";
                const isOpen = expanded.has(order.id);
                const portions = order.lines.reduce((sum, line) => sum + line.quantity, 0);
                const hasAllergens = order.lines.some((line) => line.allergens.length > 0);
                const detailsId = `kitchen-order-details-${order.id}`;
                const orderFeedback = feedback?.orderId === order.id ? feedback : null;
                return <tbody className={isOpen ? "is-open" : undefined} key={order.id}>
                  <tr className={`kitchen-order-row${orderFeedback ? ` has-${orderFeedback.kind}` : ""}`} onClick={() => toggleExpanded(order.id)}>
                    <th scope="row">
                      <button type="button" className="kitchen-order-toggle" aria-expanded={isOpen} aria-controls={detailsId}
                        onClick={(event) => { event.stopPropagation(); toggleExpanded(order.id); }}>
                        <span className="kitchen-order-chevron" aria-hidden="true">›</span>
                        {order.id.slice(0, 8).toUpperCase()}
                        {hasAllergens && <span className="kitchen-allergen-dot"><span aria-hidden="true">!</span><span className="kitchen-sr-only">Conține alergeni</span></span>}
                      </button>
                    </th>
                    <td>{formatTime(order.placedAt)}</td>
                    <td className="kitchen-col-dishes">
                      {order.lines.map((line) => displayDishName(line.name)).join(", ")}
                      {hasAllergens && <span className="kitchen-allergen-flag" title="Conține alergeni">Alergeni</span>}
                    </td>
                    <td className="kitchen-col-num">{portions}</td>
                    <td><span className={`kitchen-status kitchen-status-${key}`}>{statusName(order.status)}</span></td>
                  </tr>
                  {isOpen && <tr className="kitchen-order-details" id={detailsId}>
                    <td colSpan={5}>
                      <ul className="kitchen-line-list">{order.lines.map((line) => <li key={line.dailyMenuEntryId}>
                        <div><strong>{displayDishName(line.name)}</strong><span>{line.ingredients.length > 0 ? line.ingredients.join(", ") : "Fără ingrediente listate"}</span>
                        {line.allergens.length > 0 && <small className="kitchen-allergens">Alergeni: {line.allergens.join(", ")}</small>}</div>
                        <b>× {line.quantity}</b>
                      </li>)}</ul>
                      {canUpdate && <div className="kitchen-order-actions">
                        {(key === "placed" ? ["ready", "no-show"] as const : ["no-show"] as const).map((action) => (
                          <button key={action} type="button" onClick={() => void updateStatus(order, action)}
                            className={`kitchen-action-button ${action === "no-show" ? "kitchen-action-noshow" : "kitchen-action-picked"}`}
                            disabled={busy?.orderId === order.id}>
                            {busy?.orderId === order.id && busy.action === action ? "Se salvează…" : actionIdle[action]}
                          </button>
                        ))}
                      </div>}
                      {orderFeedback && <p className={`kitchen-inline-feedback is-${orderFeedback.kind}`}>{orderFeedback.text}</p>}
                    </td>
                  </tr>}
                </tbody>;
              })}
            </table>
            </div>
            )}
            </>
          )}
        </section>
      </section>
  );
}
