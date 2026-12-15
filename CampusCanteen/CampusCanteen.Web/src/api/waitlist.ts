import { ApiError, fetchWithSession, postJson } from "./client";

interface MyWaitlistResponse {
  dailyMenuEntryIds: string[];
}

export async function getMyWaitlist(
  accessToken: string,
  signal: AbortSignal,
): Promise<string[]> {
  const response = await fetchWithSession("/api/v1/waitlist/mine", {
    headers: { Authorization: `Bearer ${accessToken}` },
    signal,
  }, accessToken);

  if (!response.ok) {
    throw new ApiError(
      "Lista alertelor nu a putut fi încărcată.",
      response.status,
    );
  }

  const result = await response.json() as MyWaitlistResponse;
  return result.dailyMenuEntryIds;
}

export function joinWaitlist(
  accessToken: string,
  dailyMenuEntryId: string,
): Promise<void> {
  return postJson<void>(
    "/api/v1/waitlist",
    { dailyMenuEntryId },
    accessToken,
  );
}
