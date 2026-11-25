export interface ForecastDay {
  date: string;
  predictedPortions: number;
  lowerBound: number | null;
  upperBound: number | null;
}

export interface DemandForecast {
  source: string;
  scenario: string | null;
  historyFrom: string;
  historyThrough: string;
  days: number;
  selectedModel: string;
  selectedPredictions: ForecastDay[];
  warning: string | null;
}

export async function getFourWeekForecast(accessToken: string): Promise<DemandForecast> {
  const response = await fetch("/api/v1/menu/forecast?days=5&model=fourWeekAverage", {
    headers: { Authorization: `Bearer ${accessToken}` },
  });
  if (!response.ok) {
    const body = await response.text();
    const message = body.replace(/^"|"$/g, "") || `Cererea a eșuat (${response.status}).`;
    throw new Error(message);
  }
  return response.json() as Promise<DemandForecast>;
}
