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
  const url = "/api/v1/menu/forecast?days=5&model=fourWeekAverage";
  const headers = { Authorization: `Bearer ${accessToken}` };
  let response = await fetch(url, { headers });
  if (import.meta.env.DEV && response.status === 422) {
    response = await fetch(`${url}&source=synthetic&scenario=realistic`, { headers });
  }
  if (!response.ok) {
    const body = await response.text();
    const message = body.replace(/^"|"$/g, "") || `Cererea a eșuat (${response.status}).`;
    throw new Error(message);
  }
  return response.json() as Promise<DemandForecast>;
}
