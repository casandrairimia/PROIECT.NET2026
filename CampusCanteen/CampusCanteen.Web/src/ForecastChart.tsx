import { useMemo, useRef, useState, type FocusEvent, type PointerEvent } from "react";
import type { ForecastDay } from "./api/forecast";
import { niceTicks } from "./chartScale";

interface ForecastChartProps {
  days: ForecastDay[];
  modelName: string;
}

interface Tooltip {
  date: string;
  x: number;
  y: number;
  flip: boolean;
}

function formatWeekday(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "short" }).format(new Date(`${value}T12:00:00`));
}

function formatLongDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "long", day: "numeric", month: "long" }).format(new Date(`${value}T12:00:00`));
}

function formatShortDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { day: "numeric", month: "short" }).format(new Date(`${value}T12:00:00`));
}

const count = (value: number) => Math.round(value).toLocaleString("ro-RO");

function hasInterval(day: ForecastDay): day is ForecastDay & { lowerBound: number; upperBound: number } {
  return day.lowerBound != null && day.upperBound != null;
}

function accessibleLabel(day: ForecastDay): string {
  const base = `${formatLongDate(day.date)}: ${Math.round(day.predictedPortions)} porții estimate`;
  return hasInterval(day)
    ? `${base}, interval de încredere ${Math.round(day.lowerBound)}–${Math.round(day.upperBound)} porții`
    : `${base}, fără interval de încredere`;
}

// Point estimate (dot) over its confidence interval (band) for each forecast day.
export default function ForecastChart({ days, modelName }: ForecastChartProps) {
  const [tooltip, setTooltip] = useState<Tooltip | null>(null);
  const frame = useRef<HTMLDivElement>(null);
  const anyInterval = days.some(hasInterval);
  const ticks = useMemo(() => niceTicks(Math.max(0, ...days.map((day) => Math.max(day.predictedPortions, day.upperBound ?? 0)))), [days]);
  const scaleMax = ticks[ticks.length - 1] || 1;
  const percent = (value: number) => `${(Math.max(0, value) / scaleMax) * 100}%`;
  const active = tooltip ? days.find((day) => day.date === tooltip.date) : undefined;

  function showAtPointer(date: string, event: PointerEvent<HTMLElement>) {
    const box = frame.current?.getBoundingClientRect();
    if (!box) return;
    const x = event.clientX - box.left;
    setTooltip({ date, x, y: event.clientY - box.top, flip: x > box.width * 0.62 });
  }

  function showAtElement(date: string, event: FocusEvent<HTMLElement>) {
    const box = frame.current?.getBoundingClientRect();
    const dot = event.currentTarget.querySelector(".forecast-ci-dot")?.getBoundingClientRect();
    if (!box || !dot) return;
    const x = dot.right - box.left;
    setTooltip({ date, x, y: dot.top - box.top + dot.height / 2, flip: x > box.width * 0.62 });
  }

  return (
    <figure className="forecast-ci">
      <figcaption className="forecast-ci-legend">
        <span><i className="forecast-ci-key-dot" aria-hidden="true" /> Estimare ({modelName})</span>
        {anyInterval
          ? <span><i className="forecast-ci-key-band" aria-hidden="true" /> Interval de încredere</span>
          : <span className="forecast-ci-note">Modelul ales nu oferă interval de încredere; doar SSA îl calculează.</span>}
      </figcaption>
      <div className="forecast-ci-frame" ref={frame} onPointerLeave={() => setTooltip(null)}>
        <div className="forecast-ci-plot">
          <div className="forecast-ci-grid" aria-hidden="true">
            {ticks.map((tick) => <span key={tick} style={{ bottom: percent(tick) }}><small>{tick.toLocaleString("ro-RO")}</small></span>)}
          </div>
          <ul className="forecast-ci-columns" aria-label="Estimări pe zile">
            {days.map((day) => (
              <li key={day.date}
                className={`forecast-ci-column${tooltip?.date === day.date ? " is-active" : ""}${tooltip && tooltip.date !== day.date ? " is-muted" : ""}`}
                tabIndex={0}
                aria-label={accessibleLabel(day)}
                onPointerMove={(event) => showAtPointer(day.date, event)}
                onFocus={(event) => showAtElement(day.date, event)}
                onBlur={() => setTooltip(null)}>
                <span className="forecast-ci-track">
                  {hasInterval(day) && (
                    <span className="forecast-ci-band" style={{ bottom: percent(day.lowerBound), height: `calc(${percent(day.upperBound)} - ${percent(day.lowerBound)})` }} />
                  )}
                  <span className="forecast-ci-dot" style={{ bottom: percent(day.predictedPortions) }} />
                  <b className="forecast-ci-value" style={{ bottom: percent(hasInterval(day) ? day.upperBound : day.predictedPortions) }}>{count(day.predictedPortions)}</b>
                </span>
                <span className="forecast-ci-axis-label"><strong>{formatWeekday(day.date)}</strong><small>{formatShortDate(day.date)}</small></span>
              </li>
            ))}
          </ul>
        </div>
        {active && tooltip && (
          <div className={`report-tooltip forecast-ci-tooltip${tooltip.flip ? " is-flipped" : ""}`} role="presentation" style={{ left: tooltip.x, top: tooltip.y }}>
            <strong>{count(active.predictedPortions)} porții</strong>
            <span>{formatLongDate(active.date)}</span>
            {hasInterval(active)
              ? <small>Interval de încredere: {count(active.lowerBound)}–{count(active.upperBound)} porții</small>
              : <small>Modelul nu oferă interval de încredere.</small>}
            <small>Model: {modelName}</small>
          </div>
        )}
      </div>
    </figure>
  );
}
