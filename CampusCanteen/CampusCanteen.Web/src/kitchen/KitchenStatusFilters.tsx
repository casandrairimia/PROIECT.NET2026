import type { KitchenOrder } from "../api/kitchen";
import { statusKey } from "./kitchenFormat";

export type StatusFilter = "all" | "placed" | "ready" | "picked-up" | "no-show" | "cancelled";

const statusFilters: Array<{ key: StatusFilter; label: string }> = [
  { key: "all", label: "Toate" },
  { key: "placed", label: "Plasate" },
  { key: "ready", label: "Gata" },
  { key: "picked-up", label: "Ridicate" },
  { key: "no-show", label: "Neprezentate" },
  { key: "cancelled", label: "Anulate" },
];

interface KitchenStatusFiltersProps {
  orders: KitchenOrder[];
  selected: StatusFilter;
  onSelect: (filter: StatusFilter) => void;
}

export function KitchenStatusFilters({ orders, selected, onSelect }: KitchenStatusFiltersProps) {
  const statusCounts: Record<string, number> = { all: orders.length };
  for (const order of orders) {
    const key = statusKey(order.status);
    statusCounts[key] = (statusCounts[key] ?? 0) + 1;
  }

  return (
    <div className="kitchen-status-filters" role="group" aria-label="Filtrează după status">
      {statusFilters.map((filter) => (
        <button key={filter.key} type="button" aria-pressed={selected === filter.key}
          className={`kitchen-filter-chip${selected === filter.key ? " is-active" : ""}`}
          onClick={() => onSelect(filter.key)}>
          {filter.label} <span>{statusCounts[filter.key] ?? 0}</span>
        </button>
      ))}
    </div>
  );
}
