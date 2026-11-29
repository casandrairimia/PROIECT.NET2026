import type { MenuDish } from "../api/menu";

export interface CatalogFilters {
  search: string;
  availableOnly: boolean;
  excludedAllergens: string[];
}

export function normalizeSearch(value: string): string {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .trim()
    .toLocaleLowerCase("ro");
}

// The current API exposes full menus. Keep client filtering separate so a
// paginated catalog endpoint can replace it without changing cart state.
export function filterDishes(
  dishes: MenuDish[],
  filters: CatalogFilters,
): MenuDish[] {
  const search = normalizeSearch(filters.search);
  const excluded = new Set(filters.excludedAllergens.map(normalizeSearch));
  return dishes.filter(
    ({ item, availableStock }) =>
      normalizeSearch(item.title).includes(search) &&
      (!filters.availableOnly || availableStock > 0) &&
      !item.allergens.some((allergen) =>
        excluded.has(normalizeSearch(allergen)),
      ),
  );
}

export function paginateDishes(
  dishes: MenuDish[],
  requestedPage: number,
  pageSize: number,
) {
  const pageCount = Math.max(1, Math.ceil(dishes.length / pageSize));
  const page = Math.min(Math.max(1, requestedPage), pageCount);
  return {
    page,
    pageCount,
    items: dishes.slice((page - 1) * pageSize, page * pageSize),
  };
}
