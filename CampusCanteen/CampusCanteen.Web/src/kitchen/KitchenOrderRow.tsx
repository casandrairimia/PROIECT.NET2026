import type { KitchenAction, KitchenOrder } from "../api/kitchen";
import { displayDishName } from "../displayDishName";
import { actionIdle, countPortions, formatTime, orderLabel, statusKey, statusName, type ActionFeedback } from "./kitchenFormat";

interface KitchenOrderRowProps {
  order: KitchenOrder;
  isOpen: boolean;
  /** The action being saved for this order, if any. */
  busyAction: KitchenAction | null;
  /** The last action result, only when it belongs to this order. */
  feedback: ActionFeedback | null;
  onToggle: () => void;
  onAction: (action: KitchenAction) => void;
}

export function KitchenOrderRow({ order, isOpen, busyAction, feedback, onToggle, onAction }: KitchenOrderRowProps) {
  const key = statusKey(order.status);
  const canUpdate = key === "placed" || key === "ready";
  const portions = countPortions(order);
  const hasAllergens = order.lines.some((line) => line.allergens.length > 0);
  const detailsId = `kitchen-order-details-${order.id}`;

  return (
    <tbody className={isOpen ? "is-open" : undefined}>
      <tr className={`kitchen-order-row${feedback ? ` has-${feedback.kind}` : ""}`} onClick={onToggle}>
        <th scope="row">
          <button type="button" className="kitchen-order-toggle" aria-expanded={isOpen} aria-controls={detailsId}
            onClick={(event) => { event.stopPropagation(); onToggle(); }}>
            <span className="kitchen-order-chevron" aria-hidden="true">›</span>
            {orderLabel(order.id)}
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
            {(key === "placed" ? ["ready", "picked-up", "no-show"] as const : ["picked-up", "no-show"] as const).map((action) => (
              <button key={action} type="button" onClick={() => onAction(action)}
                className={`kitchen-action-button ${action === "no-show" ? "kitchen-action-noshow" : "kitchen-action-picked"}`}
                disabled={busyAction !== null}>
                {busyAction === action ? "Se salvează…" : actionIdle[action]}
              </button>
            ))}
          </div>}
          {feedback && <p className={`kitchen-inline-feedback is-${feedback.kind}`}>{feedback.text}</p>}
        </td>
      </tr>}
    </tbody>
  );
}
