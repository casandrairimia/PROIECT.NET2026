import type { KitchenSummary } from "../api/kitchen";
import { displayDishName } from "../displayDishName";

// Busiest dishes first; the rest stay one tap away so a long menu does not push the orders off screen.
const PORTIONS_PREVIEW = 12;

interface KitchenPortionsProps {
  items: KitchenSummary["items"];
  showAll: boolean;
  onToggleShowAll: () => void;
}

export function KitchenPortions({ items, showAll, onToggleShowAll }: KitchenPortionsProps) {
  const sorted = [...items].sort((a, b) => b.portions - a.portions);
  const visibleItems = showAll ? sorted : sorted.slice(0, PORTIONS_PREVIEW);

  return (
    <section className="kitchen-portions-card" aria-label="Sumar porții pe preparat">
      <h2>Porții pe preparat</h2>
      <div>{visibleItems.map((item) => <span key={item.menuItemId}><strong>{displayDishName(item.name)}</strong><b>{item.portions}</b></span>)}</div>
      {items.length > PORTIONS_PREVIEW && (
        <button type="button" className="kitchen-show-all" aria-expanded={showAll} onClick={onToggleShowAll}>
          {showAll ? "Arată mai puține" : `Arată toate cele ${items.length} preparate`}
        </button>
      )}
    </section>
  );
}
