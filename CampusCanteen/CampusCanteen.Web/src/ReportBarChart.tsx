import { useLayoutEffect, useMemo, useRef, useState, type FocusEvent, type PointerEvent } from "react";
import { niceTicks } from "./chartScale";

export interface ReportBarItem {
  id: string;
  name: string;
  portions: number;
}

interface ReportBarChartProps {
  items: ReportBarItem[];
  total: number;
  dimmed?: boolean;
}

interface Tooltip {
  id: string;
  x: number;
  y: number;
}

function share(portions: number, total: number): string {
  if (total <= 0) return "0%";
  return new Intl.NumberFormat("ro-RO", { style: "percent", maximumFractionDigits: 1 }).format(portions / total);
}

export default function ReportBarChart({ items, total, dimmed = false }: ReportBarChartProps) {
  const [tooltip, setTooltip] = useState<Tooltip | null>(null);
  const frame = useRef<HTMLDivElement>(null);
  const tip = useRef<HTMLDivElement>(null);
  const ticks = useMemo(() => niceTicks(Math.max(0, ...items.map((item) => item.portions))), [items]);
  const scaleMax = ticks[ticks.length - 1] || 1;
  const active = tooltip ? items.find((item) => item.id === tooltip.id) : undefined;

  // Open to the right of the bar end/pointer; flip to the left when that would leave the chart,
  // and as a last resort clamp inside it, so the tooltip is never cut off on narrow screens.
  useLayoutEffect(() => {
    const element = tip.current;
    const frameWidth = frame.current?.clientWidth ?? 0;
    if (!element || !tooltip) return;
    const gap = 12;
    const width = element.offsetWidth;
    let left = tooltip.x + gap;
    if (left + width > frameWidth) left = tooltip.x - gap - width;
    left = Math.min(Math.max(left, 0), Math.max(frameWidth - width, 0));
    element.style.left = `${left}px`;
    element.style.visibility = "visible";
  }, [tooltip, active]);

  function showAtPointer(id: string, event: PointerEvent<HTMLElement>) {
    const box = frame.current?.getBoundingClientRect();
    if (!box) return;
    setTooltip({ id, x: event.clientX - box.left, y: event.clientY - box.top });
  }

  function showAtElement(id: string, event: FocusEvent<HTMLElement>) {
    const box = frame.current?.getBoundingClientRect();
    const bar = event.currentTarget.querySelector(".report-bar")?.getBoundingClientRect();
    if (!box || !bar) return;
    setTooltip({ id, x: bar.right - box.left, y: bar.top - box.top + bar.height / 2 });
  }

  return (
    <div className={`report-chart${dimmed ? " is-dimmed" : ""}`} ref={frame} onPointerLeave={() => setTooltip(null)}>
      <div className="report-chart-grid" aria-hidden="true">
        {ticks.map((tick) => <span key={tick} style={{ left: `${(tick / scaleMax) * 100}%` }}><small>{tick}</small></span>)}
      </div>
      <ul className="report-chart-rows" aria-label="Porții vândute per preparat">
        {items.map((item) => {
          const label = `${item.name}: ${item.portions.toLocaleString("ro-RO")} porții, ${share(item.portions, total)} din total`;
          const width = `${Math.max((item.portions / scaleMax) * 100, item.portions > 0 ? 0.8 : 0)}%`;
          return (
            <li key={item.id}
              className={`report-chart-row${tooltip && tooltip.id !== item.id ? " is-muted" : ""}${tooltip?.id === item.id ? " is-active" : ""}`}
              tabIndex={0}
              aria-label={label}
              onPointerMove={(event) => showAtPointer(item.id, event)}
              onFocus={(event) => showAtElement(item.id, event)}
              onBlur={() => setTooltip(null)}>
              <span className="report-chart-name" title={item.name}>{item.name}</span>
              <span className="report-chart-track">
                <span className="report-bar" style={{ width }} />
                <b className="report-chart-value" style={{ left: width }}>{item.portions.toLocaleString("ro-RO")}</b>
              </span>
            </li>
          );
        })}
      </ul>
      {active && tooltip && (
        <div className="report-tooltip" role="presentation" ref={tip}
          style={{ left: 0, top: tooltip.y, visibility: "hidden" }}>
          <strong>{active.portions.toLocaleString("ro-RO")} porții</strong>
          <span>{active.name}</span>
          <small>{share(active.portions, total)} din totalul zilei</small>
        </div>
      )}
    </div>
  );
}
