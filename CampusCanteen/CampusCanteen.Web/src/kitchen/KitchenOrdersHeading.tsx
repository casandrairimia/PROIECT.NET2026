import type { PickupWindow } from "../api/kitchen";
import { formatClock, formatTime } from "./kitchenFormat";

interface KitchenOrdersHeadingProps {
  selectedWindow: PickupWindow | undefined;
  lastUpdated: Date | null;
  refreshing: boolean;
  refreshDisabled: boolean;
  onRefresh: () => void;
}

export function KitchenOrdersHeading({ selectedWindow, lastUpdated, refreshing, refreshDisabled, onRefresh }: KitchenOrdersHeadingProps) {
  return (
    <div className="kitchen-orders-heading">
      <div><h2 id="orders-heading">Comenzi</h2><p>{selectedWindow ? `${formatTime(selectedWindow.startsAt)}–${formatTime(selectedWindow.endsAt)}` : "Alege un interval de ridicare"}</p></div>
      <div className="kitchen-refresh">
        <span className={`kitchen-live${refreshing ? " is-refreshing" : ""}`} role="status" aria-live="polite">
          <i />
          {refreshing ? "Se actualizează…" : lastUpdated ? `Ultima actualizare: ${formatClock(lastUpdated)}` : "Nicio actualizare încă"}
        </span>
        <button type="button" className="kitchen-refresh-button" onClick={onRefresh}
          disabled={refreshDisabled}>Actualizează acum</button>
      </div>
    </div>
  );
}
