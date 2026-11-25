import { getJson, patchJson } from "./client";

export interface StudentNotification {
  id: string;
  orderId: string;
  status: string;
  message: string;
  createdAt: string;
  readAt: string | null;
}

export interface StudentNotificationsResponse {
  items: StudentNotification[];
  totalCount: number;
  unreadCount: number;
  page: number;
  pageSize: number;
}

export function getStudentNotifications(
  accessToken: string,
  page = 1,
  pageSize = 20,
): Promise<StudentNotificationsResponse> {
  const query = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  return getJson<StudentNotificationsResponse>(
    `/api/v1/student/notifications?${query.toString()}`,
    accessToken,
  );
}

export function markStudentNotificationRead(
  accessToken: string,
  notificationId: string,
): Promise<void> {
  return patchJson<void>(
    `/api/v1/student/notifications/${notificationId}/read`,
    undefined,
    accessToken,
  );
}
