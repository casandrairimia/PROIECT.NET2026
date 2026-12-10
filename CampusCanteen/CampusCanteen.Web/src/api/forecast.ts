import { fetchWithSession } from "./client";

export type ForecastModel = "auto" | "fourWeekAverage" | "seasonalNaive" | "ssa";
export type ConcreteForecastModel = Exclude<ForecastModel, "auto">;

export interface ForecastDay {
  date: string;
  predictedPortions: number;
  lowerBound: number | null;
  upperBound: number | null;
}

export interface BaselinePrediction {
  date: string;
  seasonalNaive: number | null;
  fourWeekAverage: number | null;
  fourWeekSamples: number;
}

export interface ModelEvaluationScore {
  model: string;
  predictions: number;
  coveragePercent: number;
  mae: number | null;
  maeOnCommonDays: number | null;
}

export interface DemandForecast {
  source: string;
  scenario: string | null;
  historyFrom: string;
  historyThrough: string;
  days: number;
  predictions: BaselinePrediction[];
  warning: string | null;
  selectedModel: string;
  selectedPredictions: ForecastDay[];
  ssaPredictions: ForecastDay[];
  selectionBasis: string;
  validationCommonDays: number;
  validationScores: ModelEvaluationScore[];
}

export interface ForecastMenuItem {
  id: string;
  name: string;
}

export class ForecastError extends Error {
  constructor(public readonly status: number, message: string) {
    super(message);
    this.name = "ForecastError";
  }
}

// Every response carries the baseline values and the SSA series, so any answer tells which
// models can cover the whole horizon - the same rule the backend uses to accept a model.
export function availableModels(forecast: DemandForecast): Set<ConcreteForecastModel> {
  const models = new Set<ConcreteForecastModel>();
  if (forecast.predictions.length > 0 && forecast.predictions.every((day) => day.fourWeekAverage != null)) models.add("fourWeekAverage");
  if (forecast.predictions.length > 0 && forecast.predictions.every((day) => day.seasonalNaive != null)) models.add("seasonalNaive");
  if (forecast.ssaPredictions.length > 0) models.add("ssa");
  return models;
}

async function request(url: string, headers: HeadersInit, accessToken: string): Promise<Response> {
  try {
    return await fetchWithSession(url, { headers }, accessToken);
  } catch {
    throw new ForecastError(0, "Serverul nu a putut fi contactat.");
  }
}

export async function getForecastMenuItems(accessToken: string): Promise<ForecastMenuItem[]> {
  const response = await request("/api/v1/menu-items", {
    Authorization: `Bearer ${accessToken}`,
  }, accessToken);
  if (!response.ok) {
    const body = (await response.text()).replace(/^"|"$/g, "");
    throw new ForecastError(response.status, body || `Cererea a eșuat (${response.status}).`);
  }
  return response.json() as Promise<ForecastMenuItem[]>;
}

export async function getForecast(
  accessToken: string,
  model: ForecastModel,
  menuItemId?: string,
): Promise<DemandForecast> {
  const query = new URLSearchParams({ days: "5", model });
  if (menuItemId) query.set("menuItemId", menuItemId);
  const url = `/api/v1/menu/forecast?${query}`;
  const headers = { Authorization: `Bearer ${accessToken}` };
  let response = await request(url, headers, accessToken);
  if (!response.ok) {
    const body = (await response.text()).replace(/^"|"$/g, "");
    // Development has no real sales yet; fall back to synthetic history only when the real
    // history is missing, never to hide that the chosen model cannot cover the horizon.
    if (import.meta.env.DEV && response.status === 422 && !body.includes("requested model")) {
      response = await request(`${url}&source=synthetic&scenario=realistic`, headers, accessToken);
      if (response.ok) return response.json() as Promise<DemandForecast>;
      const retryBody = (await response.text()).replace(/^"|"$/g, "");
      throw new ForecastError(response.status, retryBody || `Cererea a eșuat (${response.status}).`);
    }
    throw new ForecastError(response.status, body || `Cererea a eșuat (${response.status}).`);
  }
  return response.json() as Promise<DemandForecast>;
}

