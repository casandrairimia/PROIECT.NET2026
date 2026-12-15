import { fetchWithSession } from "./client";

export interface DailyDemandItem {
  date: string;
  menuItemId: string;
  menuItemName: string;
  portionsSold: number;
  isSynthetic: boolean;
}

export interface DailyReport {
  from: string;
  to: string;
  items: DailyDemandItem[];
  source: string;
  scenario: string | null;
}

export async function getDailyReport(accessToken: string, date: string): Promise<DailyReport> {
  const query = new URLSearchParams({ from: date, to: date, source: "real" });
  const response = await fetchWithSession(`/api/v1/reports/daily?${query}`, {
    headers: { Authorization: `Bearer ${accessToken}` },
  }, accessToken);
  if (!response.ok) {
    const text = await response.text();
    let message = text;
    try {
      const body = JSON.parse(text) as { detail?: string; title?: string } | string;
      message = typeof body === "string" ? body : body.detail || body.title || text;
    } catch { /* Keep the response text. */ }
    throw new Error(message || `Cererea a eșuat (${response.status}).`);
  }
  return response.json() as Promise<DailyReport>;
}
