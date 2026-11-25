export class ApiError extends Error {
  constructor(
    message: string,
    public readonly status: number,
    public readonly responseBody?: unknown,
  ) {
    super(message);
    this.name = "ApiError";
  }
}

export async function postJson<T>(
  path: string,
  body: unknown,
  accessToken?: string,
): Promise<T> {
  const headers: Record<string, string> = {
    "Content-Type": "application/json",
  };
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;

  const response = await fetch(path, {
    method: "POST",
    headers,
    body: JSON.stringify(body),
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
          : `Cererea către API a eșuat (${response.status}).`;
    }
    throw new ApiError(message, response.status, responseBody);
  }

  if (response.status === 204) return undefined as T;
  return response.json() as Promise<T>;
}
