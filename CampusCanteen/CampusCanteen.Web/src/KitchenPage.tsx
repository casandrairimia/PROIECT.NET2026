import { useEffect, useMemo, useState } from "react";
import {
  getKitchenData,
  getPickupWindows,
  markKitchenOrder,
  type KitchenData,
  type KitchenOrder,
  type PickupWindow,
} from "./api/kitchen";

interface KitchenPageProps {
  accessToken: string;
  onBackToMenu: () => void;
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

function formatDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "long", day: "numeric", month: "long", timeZone: "Europe/Bucharest" }).format(new Date(`${value}T12:00:00`));
}

function statusName(status: number | string): string {
  if (typeof status === "number") return ["Plasată", "Anulată", "Ridicată", "Neprezentat"][status] ?? "Necunoscut";
  const labels: Record<string, string> = { Placed: "Plasată", Cancelled: "Anulată", PickedUp: "Ridicată", NoShow: "Neprezentat" };
  return labels[status] ?? status;
}

function statusKey(status: number | string): string {
  if (typeof status === "number") return ["placed", "cancelled", "picked-up", "no-show"][status] ?? "unknown";
  return ({ Placed: "placed", Cancelled: "cancelled", PickedUp: "picked-up", NoShow: "no-show" } as Record<string, string>)[status] ?? "unknown";
}

export default function KitchenPage({ accessToken, onBackToMenu }: KitchenPageProps) {
  const [date, setDate] = useState(campusToday);
  const [windows, setWindows] = useState<PickupWindow[]>([]);
  const [selectedStart, setSelectedStart] = useState("");
  const [data, setData] = useState<KitchenData | null>(null);
  const [loadingWindows, setLoadingWindows] = useState(true);
  const [loadingOrders, setLoadingOrders] = useState(false);
  const [error, setError] = useState("");
  const [busyOrder, setBusyOrder] = useState("");
  const [reload, setReload] = useState(0);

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
    if (!selectedStart) { setData(null); return; }
    let active = true;
    setLoadingOrders(true);
    setError("");
    getKitchenData(accessToken, selectedStart)
      .then((result) => { if (active) setData(result); })
      .catch((reason: unknown) => { if (active) { setData(null); setError(reason instanceof Error ? reason.message : "Nu am putut încărca comenzile."); } })
      .finally(() => { if (active) setLoadingOrders(false); });
    return () => { active = false; };
  }, [accessToken, selectedStart, reload]);

  const orders = data?.orders.orders ?? [];
  const activeOrders = useMemo(() => orders.filter((order) => statusKey(order.status) === "placed"), [orders]);
  const activePortions = activeOrders.reduce((total, order) => total + order.lines.reduce((sum, line) => sum + line.quantity, 0), 0);
  const pickedUpCount = orders.filter((order) => statusKey(order.status) === "picked-up").length;
  const selectedWindow = windows.find((window) => window.startsAt === selectedStart);

  async function updateStatus(order: KitchenOrder, action: "picked-up" | "no-show") {
    setBusyOrder(order.id);
    setError("");
    try {
      await markKitchenOrder(accessToken, order.id, action);
      setReload((current) => current + 1);
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : "Nu am putut actualiza statusul.");
    } finally {
      setBusyOrder("");
    }
  }

  return (
    <main className="kitchen-page">
      <header className="kitchen-header">
        <a className="brand" href="#meniu" onClick={(event) => { event.preventDefault(); onBackToMenu(); }}>
          <span aria-hidden="true" className="brand-mark">🍽</span><span>Cantina Campus</span>
        </a>
        <button className="account-button" onClick={onBackToMenu} type="button">← Înapoi la meniu</button>
      </header>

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

        <p className="kitchen-date-label">{formatDate(date)}</p>
        {error && <div className="kitchen-error" role="alert">{error}</div>}
        <div className="kitchen-summary" aria-label="Sumar comenzi">
          <article><span>Comenzi în interval</span><strong>{loadingOrders ? "…" : orders.length}</strong><small>Include toate statusurile</small></article>
          <article><span>De pregătit</span><strong>{loadingOrders ? "…" : activePortions}</strong><small>Porții din comenzile plasate</small></article>
          <article><span>Ridicate</span><strong>{loadingOrders ? "…" : pickedUpCount}</strong><small>Comenzi predate clientului</small></article>
        </div>

        {data && data.summary.items.length > 0 && <section className="kitchen-portions-card" aria-label="Sumar porții pe preparat">
          <h2>Porții pe preparat</h2>
          <div>{data.summary.items.map((item) => <span key={item.menuItemId}><strong>{item.name}</strong><b>{item.portions}</b></span>)}</div>
        </section>}

        <section className="kitchen-orders-card" aria-labelledby="orders-heading">
          <div className="kitchen-orders-heading">
            <div><h2 id="orders-heading">Comenzi</h2><p>{selectedWindow ? `${formatTime(selectedWindow.startsAt)}–${formatTime(selectedWindow.endsAt)}` : "Alege un interval de ridicare"}</p></div>
            <span className="kitchen-live"><i /> Date actualizate din sistem</span>
          </div>
          {loadingWindows || loadingOrders ? <div className="kitchen-empty" role="status">Se încarcă comenzile…</div> : orders.length === 0 ? (
            <div className="kitchen-empty"><span aria-hidden="true" className="kitchen-empty-icon">⌑</span><h3>Nu sunt comenzi în acest interval</h3><p>Alege alt interval sau altă dată.</p></div>
          ) : (
            <div className="kitchen-order-list">
              {orders.map((order) => {
                const key = statusKey(order.status);
                const canUpdate = key === "placed";
                return <article className="kitchen-order" key={order.id}>
                  <div className="kitchen-order-top">
                    <div><span className="kitchen-order-id">Comanda {order.id.slice(0, 8).toUpperCase()}</span><small>plasată la {formatTime(order.placedAt)}</small></div>
                    <span className={`kitchen-status kitchen-status-${key}`}>{statusName(order.status)}</span>
                  </div>
                  <ul className="kitchen-line-list">{order.lines.map((line) => <li key={line.dailyMenuEntryId}>
                    <div><strong>{line.name}</strong><span>{line.quantity} porț. {line.ingredients.length > 0 ? `· ${line.ingredients.join(", ")}` : ""}</span>
                    {line.allergens.length > 0 && <small className="kitchen-allergens">Alergeni: {line.allergens.join(", ")}</small>}</div>
                    <b>× {line.quantity}</b>
                  </li>)}</ul>
                  {canUpdate && <div className="kitchen-order-actions">
                    <button className="kitchen-action-button kitchen-action-picked" disabled={busyOrder === order.id} onClick={() => void updateStatus(order, "picked-up")} type="button">{busyOrder === order.id ? "Se salvează…" : "Marchează ridicată"}</button>
                    <button className="kitchen-action-button kitchen-action-noshow" disabled={busyOrder === order.id} onClick={() => void updateStatus(order, "no-show")} type="button">Marchează neprezentat</button>
                  </div>}
                </article>;
              })}
            </div>
          )}
        </section>
      </section>
    </main>
  );
}
