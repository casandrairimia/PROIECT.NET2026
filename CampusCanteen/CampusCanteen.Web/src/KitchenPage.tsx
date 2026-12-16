import KitchenStockPanel from "./KitchenStockPanel";
import { useEffect, useRef, useState } from "react";
import {
  getKitchenData,
  getPickupWindows,
  markKitchenOrder,
  KitchenActionError,
  type KitchenAction,
  type KitchenData,
  type KitchenOrder,
  type PickupWindow,
} from "./api/kitchen";
import { KitchenFeedback } from "./kitchen/KitchenFeedback";
import { KitchenFilters } from "./kitchen/KitchenFilters";
import { KitchenOrdersHeading } from "./kitchen/KitchenOrdersHeading";
import { KitchenOrdersTable } from "./kitchen/KitchenOrdersTable";
import { KitchenPickupVerification } from "./kitchen/KitchenPickupVerification";
import { KitchenPortions } from "./kitchen/KitchenPortions";
import { KitchenStatusFilters, type StatusFilter } from "./kitchen/KitchenStatusFilters";
import { KitchenSummaryCards } from "./kitchen/KitchenSummaryCards";
import {
  actionSuccess,
  actionVerb,
  campusToday,
  formatDate,
  orderLabel,
  refusalReason,
  statusKey,
  type ActionFeedback,
} from "./kitchen/kitchenFormat";

interface KitchenPageProps {
  accessToken: string;
}

const REFRESH_INTERVAL_MS = 20_000;
const SUCCESS_FEEDBACK_MS = 6_000;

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
  // The action being saved for each order; several orders can be updated at the same time.
  const [busyActions, setBusyActions] = useState<ReadonlyMap<string, KitchenAction>>(() => new Map());
  const [feedback, setFeedback] = useState<ActionFeedback | null>(null);
  const [reload, setReload] = useState(0);
  const [refreshing, setRefreshing] = useState(false);
  const [lastUpdated, setLastUpdated] = useState<Date | null>(null);
  const [refreshError, setRefreshError] = useState("");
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
    setBusyActions((current) => new Map(current).set(order.id, action));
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
      setBusyActions((current) => {
        const next = new Map(current);
        next.delete(order.id);
        return next;
      });
    }
  }

  return (
    <section className="kitchen-content" aria-labelledby="kitchen-title">
        <div className="kitchen-eyebrow">SPAȚIU PERSONAL · BUCĂTĂRIE</div>
        <div className="kitchen-title-row">
          <div><h1 id="kitchen-title">Panoul bucătăriei</h1><p className="kitchen-subtitle">Comenzile organizate după intervalul de ridicare.</p></div>
          <KitchenFilters
            date={date}
            windows={windows}
            selectedStart={selectedStart}
            loadingWindows={loadingWindows}
            onDateChange={setDate}
            onWindowChange={setSelectedStart}
          />
        </div>

        {date && <p className="kitchen-date-label">{formatDate(date)}</p>}
        {error && <div className="kitchen-error" role="alert">{error}</div>}
        {refreshError && <div className="kitchen-error" role="alert">{refreshError}</div>}
        <KitchenSummaryCards orders={orders} loading={loadingOrders} />

        {date && <KitchenStockPanel key={date} accessToken={accessToken} date={date} />}

        {data && data.summary.items.length > 0 && (
          <KitchenPortions
            items={data.summary.items}
            showAll={showAllPortions}
            onToggleShowAll={() => setShowAllPortions((current) => !current)}
          />
        )}

        <section className="kitchen-orders-card" aria-labelledby="orders-heading">
          <KitchenPickupVerification
            accessToken={accessToken}
            onConfirmed={() => setReload((current) => current + 1)}
          />
          <KitchenOrdersHeading
            selectedWindow={selectedWindow}
            lastUpdated={lastUpdated}
            refreshing={refreshing}
            refreshDisabled={!selectedStart || loadingOrders || refreshing}
            onRefresh={() => setReload((current) => current + 1)}
          />
          <KitchenFeedback feedback={feedback} onClose={() => setFeedback(null)} />
          {loadingWindows || loadingOrders ? <div className="kitchen-empty" role="status">Se încarcă comenzile…</div> : orders.length === 0 ? (
            <div className="kitchen-empty"><span aria-hidden="true" className="kitchen-empty-icon">⌑</span><h3>Nu sunt comenzi în acest interval</h3><p>Alege alt interval sau altă dată.</p></div>
          ) : (
            <>
              <KitchenStatusFilters orders={orders} selected={statusFilter} onSelect={setStatusFilter} />
              {visibleOrders.length === 0 ? (
                <div className="kitchen-empty kitchen-empty-compact"><h3>Nicio comandă cu acest status</h3><p>Alege alt filtru.</p></div>
              ) : (
                <KitchenOrdersTable
                  orders={visibleOrders}
                  expanded={expanded}
                  busyActions={busyActions}
                  feedback={feedback}
                  onToggle={toggleExpanded}
                  onAction={(order, action) => void updateStatus(order, action)}
                />
              )}
            </>
          )}
        </section>
      </section>
  );
}
