import { KitchenActionError, type KitchenAction, type KitchenOrder } from "../api/kitchen";

export function campusToday(): string {
  const parts = new Intl.DateTimeFormat("en-CA", {
    year: "numeric", month: "2-digit", day: "2-digit", timeZone: "Europe/Bucharest",
  }).formatToParts(new Date());
  const part = (type: string) => parts.find((item) => item.type === type)?.value ?? "";
  return `${part("year")}-${part("month")}-${part("day")}`;
}

export function formatTime(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { hour: "2-digit", minute: "2-digit", timeZone: "Europe/Bucharest" }).format(new Date(value));
}

export interface ActionFeedback {
  orderId: string;
  kind: "success" | "error";
  text: string;
}

export const actionSuccess: Record<KitchenAction, string> = {
  ready: "este gata de ridicare",
  "picked-up": "a fost marcată ca ridicată",
  "no-show": "a fost marcată ca neprezentat",
};

export const actionVerb: Record<KitchenAction, string> = {
  ready: "marcată ca gata",
  "picked-up": "marcată ca ridicată",
  "no-show": "marcată ca neprezentat",
};

export const actionIdle: Record<KitchenAction, string> = {
  ready: "Comandă gata",
  "picked-up": "Marchează ridicată",
  "no-show": "Marchează neprezentat",
};

export function orderLabel(orderId: string): string {
  return orderId.slice(0, 8).toUpperCase();
}

// The API sends refusal reasons in English; known ones get a Romanian explanation.
export function refusalReason(reason: unknown): string {
  if (!(reason instanceof KitchenActionError)) return "A apărut o eroare neașteptată. Încearcă din nou.";
  const message = reason.message;
  if (reason.status === 0) return "Serverul nu a putut fi contactat. Verifică conexiunea și încearcă din nou.";
  if (reason.status === 401) return "Sesiunea a expirat. Autentifică-te din nou.";
  if (reason.status === 403) return "Contul tău nu are dreptul să modifice comenzi.";
  if (reason.status === 404) return "Comanda nu mai există.";
  if (reason.status === 409) {
    if (message.includes("no-show only after")) return "Poate fi marcată ca neprezentat doar după ce se termină intervalul de ridicare.";
    if (message.includes("Only a placed order")) return "Statusul ei s-a schimbat între timp. Lista a fost actualizată.";
    return message ? `${message} Lista a fost actualizată.` : "Comanda s-a modificat între timp. Lista a fost actualizată.";
  }
  if (reason.status >= 500) return "Serverul a întâmpinat o eroare. Încearcă din nou.";
  return message || `Cererea a fost refuzată (${reason.status}).`;
}

export function formatClock(value: Date): string {
  return new Intl.DateTimeFormat("ro-RO", { hour: "2-digit", minute: "2-digit", second: "2-digit", timeZone: "Europe/Bucharest" }).format(value);
}

export function formatDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", { weekday: "long", day: "numeric", month: "long", timeZone: "Europe/Bucharest" }).format(new Date(`${value}T12:00:00`));
}

export function statusName(status: number | string): string {
  if (typeof status === "number") return ["Plasată", "Anulată", "Ridicată", "Neprezentat", "Gata de ridicare"][status] ?? "Necunoscut";
  const labels: Record<string, string> = { Placed: "Plasată", Cancelled: "Anulată", PickedUp: "Ridicată", NoShow: "Neprezentat", Ready: "Gata de ridicare" };
  return labels[status] ?? status;
}

export function statusKey(status: number | string): string {
  if (typeof status === "number") return ["placed", "cancelled", "picked-up", "no-show", "ready"][status] ?? "unknown";
  return ({ Placed: "placed", Cancelled: "cancelled", PickedUp: "picked-up", NoShow: "no-show", Ready: "ready" } as Record<string, string>)[status] ?? "unknown";
}

export function countPortions(order: KitchenOrder): number {
  return order.lines.reduce((sum, line) => sum + line.quantity, 0);
}
