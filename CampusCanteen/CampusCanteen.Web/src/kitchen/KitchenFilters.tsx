import type { PickupWindow } from "../api/kitchen";
import { formatTime } from "./kitchenFormat";

interface KitchenFiltersProps {
  date: string;
  windows: PickupWindow[];
  selectedStart: string;
  loadingWindows: boolean;
  onDateChange: (date: string) => void;
  onWindowChange: (startsAt: string) => void;
}

export function KitchenFilters({ date, windows, selectedStart, loadingWindows, onDateChange, onWindowChange }: KitchenFiltersProps) {
  return (
    <div className="kitchen-filters">
      <label className="kitchen-select-label" htmlFor="kitchen-date">Data
        <input id="kitchen-date" type="date" value={date} onChange={(event) => onDateChange(event.target.value)} />
      </label>
      <label className="kitchen-select-label" htmlFor="pickup-window">Interval de ridicare
        <select id="pickup-window" value={selectedStart} onChange={(event) => onWindowChange(event.target.value)} disabled={loadingWindows || windows.length === 0}>
          {windows.length === 0 && <option value="">Nu există intervale</option>}
          {windows.map((window) => <option key={window.id} value={window.startsAt}>{formatTime(window.startsAt)}–{formatTime(window.endsAt)}</option>)}
        </select>
      </label>
    </div>
  );
}
