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
  const fallback =
    response.status === 401
      ? "Autentifică-te pentru a continua."
      : `Cererea către API a eșuat (${response.status}).`;

  if (
    response.headers.get("content-type")?.includes("json") &&
    text.startsWith('"')
  ) {
    return new Error(JSON.parse(text) as string);
  }

  if (
    response.headers.get("content-type")?.includes("json") &&
    text.startsWith("{")
  ) {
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
  return getJson<MenuItem>(
    `/api/v1/menu-items/${encodeURIComponent(id)}`,
    signal,
  );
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

export interface MenuCatalogItem {
  id: string;
  name: string;
  description: string;
  price: number;
  ingredients: string[];
  allergens: string[];
  imageUrl: string | null;
  initialStock: number;
  availableStock: number;
}

export interface MenuCatalogPage {
  items: MenuCatalogItem[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface MenuCatalogFilters {
  search: string;
  availableOnly: boolean;
  excludedAllergens: string[];
  page: number;
}

export function getDailyMenuItems(
  menuId: string,
  filters: MenuCatalogFilters,
  signal?: AbortSignal,
): Promise<MenuCatalogPage> {
  const query = new URLSearchParams({
    page: String(filters.page),
    pageSize: "9",
  });
  if (filters.search.trim()) query.set("search", filters.search.trim());
  if (filters.availableOnly) query.set("availableOnly", "true");
  for (const allergen of filters.excludedAllergens)
    query.append("excludeAllergen", allergen);
  return getJson<MenuCatalogPage>(
    `/api/v2/daily-menus/${encodeURIComponent(menuId)}/items?${query}`,
    signal,
  );
}

// Catalog IDs identify dishes; placing an order requires the daily menu entry ID.
export function catalogDishes(
  menu: DailyMenu,
  items: MenuCatalogItem[],
): MenuDish[] {
  const entries = new Map(
    menu.entries.map((entry) => [entry.menuItemId, entry.id]),
  );
  return items.map(
    ({ name, availableStock, initialStock: _initialStock, ...item }) => {
      const entryId = entries.get(item.id);
      if (!entryId)
        throw new Error(
          "Meniul s-a modificat. Reincarca pagina pentru a continua.",
        );
      return { entryId, item: { ...item, title: name }, availableStock };
    },
  );
}
