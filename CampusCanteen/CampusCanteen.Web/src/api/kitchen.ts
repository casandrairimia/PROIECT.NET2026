import { fetchWithSession } from "./client";

export interface PickupWindow {
  id: string;
  startsAt: string;
  endsAt: string;
  capacity: number;
  availableSeats: number;
  isAvailable: boolean;
}

export interface KitchenOrderLine {
  dailyMenuEntryId: string;
  menuItemId: string;
  name: string;
  quantity: number;
  ingredients: string[];
  allergens: string[];
}

export interface KitchenOrder {
  id: string;
  studentId: string;
  status: number | string;
  placedAt: string;
  lines: KitchenOrderLine[];
}

export interface PickupCodeSummary {
  orderReference: string;
  pickupStartsAt: string;
  pickupEndsAt: string;
  status: string;
  totalPrice: number;
  items: Array<{ name: string; quantity: number }>;
}

export interface KitchenOrdersResponse {
  pickupWindowId: string;
  startsAt: string;
  endsAt: string;
  orders: KitchenOrder[];
}

export interface KitchenSummary {
  pickupWindowId: string;
  startsAt: string;
  endsAt: string;
  items: Array<{ menuItemId: string; name: string; portions: number }>;
}

export interface KitchenData {
  orders: KitchenOrdersResponse;
  summary: KitchenSummary;
}

export interface KitchenLowStock {
  threshold: number;
  items: Array<{ entryId: string; name: string; availableStock: number }>;
}

export async function getKitchenLowStock(accessToken: string, date: string, signal: AbortSignal): Promise<KitchenLowStock> {
  const response = await fetchWithSession(`/api/v1/kitchen/stock/low?date=${encodeURIComponent(date)}`, {
    headers: authHeaders(accessToken),
    signal,
  }, accessToken);
  await ensureOk(response);
  return response.json();
}

async function ensureOk(response: Response): Promise<void> {
  if (response.ok) return;
  const text = await response.text();
  let message = text;
  try {
    const body = JSON.parse(text) as { detail?: string; title?: string } | string;
    message = typeof body === "string" ? body : body.detail || body.title || text;
  } catch { /* Keep the response text. */ }
  if (!message) message = `Cererea a eșuat (${response.status}).`;
  throw new Error(message);
}

function authHeaders(accessToken: string): HeadersInit {
  return { Authorization: `Bearer ${accessToken}` };
}

export async function getPickupWindows(accessToken: string, date: string): Promise<PickupWindow[]> {
  const response = await fetchWithSession(`/api/pickup-windows?date=${encodeURIComponent(date)}`, {
    headers: authHeaders(accessToken),
  }, accessToken);
  await ensureOk(response);
  return response.json() as Promise<PickupWindow[]>;
}

export async function getKitchenData(accessToken: string, startsAt: string): Promise<KitchenData> {
  const query = `startsAt=${encodeURIComponent(startsAt)}`;
  const [ordersResponse, summaryResponse] = await Promise.all([
    fetchWithSession(`/api/v1/kitchen/orders?${query}`, { headers: authHeaders(accessToken) }, accessToken),
    fetchWithSession(`/api/v1/kitchen/orders/summary?${query}`, { headers: authHeaders(accessToken) }, accessToken),
  ]);
  await Promise.all([ensureOk(ordersResponse), ensureOk(summaryResponse)]);
  const [orders, summary] = await Promise.all([
    ordersResponse.json() as Promise<KitchenOrdersResponse>,
    summaryResponse.json() as Promise<KitchenSummary>,
  ]);
  return { orders, summary };
}

export type KitchenAction = "ready" | "no-show";

// Carries the HTTP status so the page can explain a refusal (404, 409, ...) in Romanian.
// status 0 means the request never reached the server.
export class KitchenActionError extends Error {
  constructor(public readonly status: number, message: string) {
    super(message);
    this.name = "KitchenActionError";
  }
}

export async function markKitchenOrder(accessToken: string, orderId: string, action: KitchenAction): Promise<void> {
  let response: Response;
  try {
    response = await fetchWithSession(`/api/v1/kitchen/orders/${encodeURIComponent(orderId)}/${action}`, {
      method: "PATCH",
      headers: authHeaders(accessToken),
    }, accessToken);
  } catch {
    throw new KitchenActionError(0, "");
  }
  if (response.ok) return;
  try {
    await ensureOk(response);
  } catch (reason) {
    throw new KitchenActionError(response.status, reason instanceof Error ? reason.message : "");
  }
  throw new KitchenActionError(response.status, "");
}

async function pickupCodeRequest(accessToken: string, path: string, code: string): Promise<PickupCodeSummary> {
  let response: Response;
  try {
    response = await fetch(`/api/v1/kitchen/orders/${path}`, {
      method: "POST",
      headers: { ...authHeaders(accessToken), "Content-Type": "application/json" },
      body: JSON.stringify({ code }),
    });
  } catch {
    throw new KitchenActionError(0, "");
  }
  if (!response.ok) {
    try { await ensureOk(response); }
    catch (reason) { throw new KitchenActionError(response.status, reason instanceof Error ? reason.message : ""); }
    throw new KitchenActionError(response.status, "");
  }
  return response.json() as Promise<PickupCodeSummary>;
}

export const verifyPickupCode = (accessToken: string, code: string) => pickupCodeRequest(accessToken, "verify-pickup", code);
export const confirmPickupCode = (accessToken: string, code: string) => pickupCodeRequest(accessToken, "confirm-pickup", code);
