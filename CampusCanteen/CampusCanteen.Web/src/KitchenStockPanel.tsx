import { useEffect, useState } from "react";
import { getKitchenLowStock, type KitchenLowStock } from "./api/kitchen";
import { displayDishName } from "./displayDishName";

function portionCount(count: number): string {
  if (count === 1) return "1 porție";
  const needsDe = count >= 20 && (count % 100 === 0 || count % 100 >= 20);
  return `${count}${needsDe ? " de" : ""} porții`;
}

export default function KitchenStockPanel({ accessToken, date }: { accessToken: string; date: string }) {
  const [stock, setStock] = useState<KitchenLowStock | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    let timer: number;
    async function refresh() {
      try {
        const result = await getKitchenLowStock(accessToken, date, controller.signal);
        if (!controller.signal.aborted) {
          setStock(result);
          setFailed(false);
        }
      } catch {
        if (!controller.signal.aborted) setFailed(true);
      } finally {
        if (!controller.signal.aborted) timer = window.setTimeout(refresh, 20_000);
      }
    }
    void refresh();
    return () => {
      controller.abort();
      window.clearTimeout(timer);
    };
  }, [accessToken, date]);

  return (
    <section className="kitchen-portions-card" aria-labelledby="stock-heading">
      <h2 id="stock-heading">Preparate cu stoc redus{stock && ` · sub ${portionCount(stock.threshold)}`}</h2>
      {failed && <p role="alert">Stocul nu a putut fi actualizat.</p>}
      {!stock && !failed && <p role="status">Se încarcă stocul…</p>}
      {stock && (stock.items.length === 0
        ? <p>Niciun preparat sub prag pentru data selectată.</p>
        : <div>{stock.items.map((item) => <span key={item.entryId}>
            <strong>{displayDishName(item.name)}</strong>
            <b>{item.availableStock === 0 ? "Stoc epuizat" : portionCount(item.availableStock)}</b>
          </span>)}</div>)}
    </section>
  );
}
