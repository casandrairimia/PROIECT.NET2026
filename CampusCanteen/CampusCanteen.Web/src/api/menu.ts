export interface DailyMenuEntry {
  id: string;
  menuItemId: string;
  availableStock: number;
}

export interface DailyMenu {
  id: string;
  date: string;
  orderCutoff: string;
  isPublished: boolean;
  entries: DailyMenuEntry[];
}

export interface MenuItem {
  id: string;
  title: string;
  description: string;
  price: number;
  ingredients: string[];
  allergens: string[];
  imageUrl?: string | null;
}

export interface PickupWindow {
  id: string;
  startsAt: string;
  endsAt: string;
  availableSeats: number;
  isAvailable: boolean;
}

export interface MenuDish {
  entryId: string;
  item: MenuItem;
  availableStock: number;
}

export async function readApiError(response: Response): Promise<Error> {
  const text = await response.text();
  const fallback = response.status === 401
    ? "Autentifică-te pentru a continua."
    : `Cererea către API a eșuat (${response.status}).`;

  if (response.headers.get("content-type")?.includes("json") && text.startsWith('"')) {
    return new Error(JSON.parse(text) as string);
  }

  if (response.headers.get("content-type")?.includes("json") && text.startsWith("{")) {
    const body = JSON.parse(text) as { message?: string };
    return new Error(body.message ?? fallback);
  }
  return new Error(text || fallback);
}

async function getJson<T>(path: string, signal?: AbortSignal): Promise<T> {
  const response = await fetch(path, { signal });
  if (!response.ok) {
    const responseText = await response.text();
    throw new Error(
      responseText || `Cererea către API a eșuat (${response.status}).`,
    );
  }
  return response.json() as Promise<T>;
}

export function getDailyMenus(signal?: AbortSignal): Promise<DailyMenu[]> {
  return getJson<DailyMenu[]>("/api/v1/daily-menus", signal);
}

export function getMenuItem(
  id: string,
  signal?: AbortSignal,
): Promise<MenuItem> {
  return getJson<MenuItem>(`/api/v1/menu-items/${encodeURIComponent(id)}`, signal);
}

export function getPickupWindows(
  date: string,
  signal?: AbortSignal,
): Promise<PickupWindow[]> {
  return getJson<PickupWindow[]>(
    `/api/pickup-windows?date=${encodeURIComponent(date)}`,
    signal,
  );
}
