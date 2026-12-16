import type { KitchenOrder } from "../api/kitchen";
import { countPortions, statusKey } from "./kitchenFormat";

export function KitchenSummaryCards({ orders, loading }: { orders: KitchenOrder[]; loading: boolean }) {
  const activePortions = orders
    .filter((order) => statusKey(order.status) === "placed")
    .reduce((total, order) => total + countPortions(order), 0);
  const pickedUpCount = orders.filter((order) => statusKey(order.status) === "picked-up").length;

  return (
    <div className="kitchen-summary" aria-label="Sumar comenzi">
      <article><span>Comenzi în interval</span><strong>{loading ? "…" : orders.length}</strong><small>Include toate statusurile</small></article>
      <article><span>De pregătit</span><strong>{loading ? "…" : activePortions}</strong><small>Porții din comenzile plasate</small></article>
      <article><span>Ridicate</span><strong>{loading ? "…" : pickedUpCount}</strong><small>Comenzi predate clientului</small></article>
    </div>
  );
}
