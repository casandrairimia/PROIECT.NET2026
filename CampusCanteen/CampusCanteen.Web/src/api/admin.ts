import { deleteJson, getJson, postEmpty, postJson, putJson } from "./client";

export interface AdminMenuItem {
  id: string;
  name: string;
  description: string;
  price: number;
}

export interface AdminMenuItemDetails {
  id: string;
  title: string;
  description: string;
  price: number;
  ingredients: string[];
  allergens: string[];
  imageUrl: string | null;
}

export interface AdminMenuEntry {
  id: string;
  menuItemId: string;
  initialStock: number;
  availableStock: number;
  version: number;
}

export interface AdminDailyMenu {
  id: string;
  date: string;
  orderCutoff: string;
  isPublished: boolean;
  entries: AdminMenuEntry[];
}

export interface MenuItemInput {
  title: string;
  description: string;
  price: number;
  ingredients: string[];
  allergens: string[];
  imageUrl: string | null;
}

export interface MenuItemUpdateInput {
  name: string;
  description: string;
  price: number;
  imageUrl: string | null;
}

export interface DailyMenuInput {
  date: string;
  orderCutoff: string;
  entries?: Array<{ menuItemId: string; initialStock: number }>;
}

export function getAdminMenuItems(accessToken: string): Promise<AdminMenuItem[]> {
  return getJson<AdminMenuItem[]>("/api/v1/menu-items", accessToken);
}

export function getAdminMenuItem(accessToken: string, id: string): Promise<AdminMenuItemDetails> {
  return getJson<AdminMenuItemDetails>(`/api/v1/menu-items/${encodeURIComponent(id)}`, accessToken);
}

export function getAdminDailyMenus(accessToken: string): Promise<AdminDailyMenu[]> {
  return getJson<AdminDailyMenu[]>("/api/v1/daily-menus", accessToken);
}

export function createMenuItem(accessToken: string, input: MenuItemInput): Promise<AdminMenuItem> {
  return postJson<AdminMenuItem>("/api/v1/menu-items", input, accessToken);
}

export function updateMenuItem(
  accessToken: string,
  id: string,
  input: MenuItemUpdateInput,
): Promise<AdminMenuItem> {
  return putJson<AdminMenuItem>(`/api/v1/menu-items/${encodeURIComponent(id)}`, input, accessToken);
}

export function deleteMenuItem(accessToken: string, id: string): Promise<void> {
  return deleteJson<void>(`/api/v1/menu-items/${encodeURIComponent(id)}`, accessToken);
}

export function createDailyMenu(
  accessToken: string,
  input: Pick<DailyMenuInput, "date" | "orderCutoff">,
): Promise<Pick<AdminDailyMenu, "id" | "date" | "orderCutoff" | "isPublished">> {
  return postJson("/api/v1/daily-menus", input, accessToken);
}

export function updateDailyMenu(
  accessToken: string,
  id: string,
  input: DailyMenuInput,
): Promise<AdminDailyMenu> {
  return putJson<AdminDailyMenu>(`/api/v1/daily-menus/${encodeURIComponent(id)}`, input, accessToken);
}

export function publishDailyMenu(accessToken: string, id: string): Promise<unknown> {
  return postEmpty(`/api/v1/daily-menus/${encodeURIComponent(id)}/publish`, accessToken);
}
