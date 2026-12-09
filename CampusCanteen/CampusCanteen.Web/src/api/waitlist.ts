import { deleteJson, getJson, postJson } from "./client";

export function getMyWaitlist(accessToken: string): Promise<string[]> {
  return getJson<string[]>("/api/v1/waitlist", accessToken);
}

export function joinWaitlist(
  dailyMenuEntryId: string,
  accessToken: string,
): Promise<void> {
  return postJson<void>("/api/v1/waitlist", { dailyMenuEntryId }, accessToken);
}

export function leaveWaitlist(
  dailyMenuEntryId: string,
  accessToken: string,
): Promise<void> {
  return deleteJson<void>("/api/v1/waitlist", { dailyMenuEntryId }, accessToken);
}
