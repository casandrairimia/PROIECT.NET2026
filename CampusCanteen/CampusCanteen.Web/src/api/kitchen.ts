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
  const response = await fetch(`/api/pickup-windows?date=${encodeURIComponent(date)}`, {
    headers: authHeaders(accessToken),
  });
  await ensureOk(response);
  return response.json() as Promise<PickupWindow[]>;
}

export async function getKitchenData(accessToken: string, startsAt: string): Promise<KitchenData> {
  const query = `startsAt=${encodeURIComponent(startsAt)}`;
  const [ordersResponse, summaryResponse] = await Promise.all([
    fetch(`/api/v1/kitchen/orders?${query}`, { headers: authHeaders(accessToken) }),
    fetch(`/api/v1/kitchen/orders/summary?${query}`, { headers: authHeaders(accessToken) }),
  ]);
  await Promise.all([ensureOk(ordersResponse), ensureOk(summaryResponse)]);
  const [orders, summary] = await Promise.all([
    ordersResponse.json() as Promise<KitchenOrdersResponse>,
    summaryResponse.json() as Promise<KitchenSummary>,
  ]);
  return { orders, summary };
}

export async function markKitchenOrder(accessToken: string, orderId: string, action: "ready" | "picked-up" | "no-show"): Promise<void> {
  const response = await fetch(`/api/v1/kitchen/orders/${encodeURIComponent(orderId)}/${action}`, {
    method: "PATCH",
    headers: authHeaders(accessToken),
  });
  await ensureOk(response);
}
