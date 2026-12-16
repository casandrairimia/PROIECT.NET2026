export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly responseBody?: unknown,
    public readonly retryAfterSeconds?: number,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export const SESSION_EXPIRED_EVENT = "campusCanteen:session-expired";
const ACCESS_TOKEN_STORAGE_KEY = "campusCanteenAccessToken";

export async function fetchWithSession(
  input: RequestInfo | URL,
  init: RequestInit,
  accessToken: string,
): Promise<Response> {
  const response = await fetch(input, init);
  if (
    response.status === 401 &&
    accessToken &&
    sessionStorage.getItem(ACCESS_TOKEN_STORAGE_KEY) === accessToken
  ) {
    window.dispatchEvent(new Event(SESSION_EXPIRED_EVENT));
  }
  return response;
}

export async function requestJson<T>(
  path: string,
  method: "GET" | "POST" | "PATCH" | "PUT" | "DELETE",
  body?: unknown,
  accessToken?: string,
  extraHeaders?: Record<string, string>,
): Promise<T> {
  const headers: Record<string, string> = {
    Accept: "application/json",
    ...extraHeaders,
  };
  if (body !== undefined) headers["Content-Type"] = "application/json";
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;

  const response = accessToken
    ? await fetchWithSession(path, {
        method,
        headers,
        ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
      }, accessToken)
    : await fetch(path, {
        method,
        headers,
        ...(body !== undefined ? { body: JSON.stringify(body) } : {}),
      });

  if (!response.ok) {
    const responseText = await response.text();
    let message = responseText;
    let responseBody: unknown;

    if (responseText) {
      try {
        const payload: unknown = JSON.parse(responseText);
        responseBody = payload;
        if (typeof payload === "string") {
          message = payload;
        } else if (payload && typeof payload === "object") {
          const error = payload as Record<string, unknown>;
          message =
            (typeof error.message === "string" && error.message) ||
            (typeof error.detail === "string" && error.detail) ||
            (typeof error.title === "string" && error.title) ||
            responseText;
        }
      } catch {
        message = responseText;
      }
    }

    if (!message) {
      message =
        response.status === 401
          ? "Sesiunea a expirat sau datele de autentificare nu sunt valide."
          : response.status === 429
            ? "Ai făcut prea multe încercări. Încearcă din nou mai târziu."
          : `Cererea către API a eșuat (${response.status}).`;
    }
    const retryAfterHeader = response.headers.get("Retry-After");
    const retryAfterSeconds = retryAfterHeader ? Number(retryAfterHeader) : undefined;
    throw new ApiError(
      message,
      response.status,
      responseBody,
      retryAfterSeconds !== undefined && Number.isFinite(retryAfterSeconds)
        ? retryAfterSeconds
        : undefined,
    );
  }

  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}

export function postJson<T>(
  path: string,
  body: unknown,
  accessToken?: string,
  extraHeaders?: Record<string, string>,
): Promise<T> {
  return requestJson<T>(path, "POST", body, accessToken, extraHeaders);
}

export function postEmpty<T>(path: string, accessToken?: string): Promise<T> {
  return requestJson<T>(path, "POST", undefined, accessToken);
}

export function getJson<T>(path: string, accessToken?: string): Promise<T> {
  return requestJson<T>(path, "GET", undefined, accessToken);
}

export function patchJson<T>(
  path: string,
  body: unknown,
  accessToken?: string,
): Promise<T> {
  return requestJson<T>(path, "PATCH", body, accessToken);
}

export function putJson<T>(path: string, body: unknown, accessToken?: string): Promise<T> {
  return requestJson<T>(path, "PUT", body, accessToken);
}

export function deleteJson<T>(path: string, accessToken?: string): Promise<T> {
  return requestJson<T>(path, "DELETE", undefined, accessToken);
}
