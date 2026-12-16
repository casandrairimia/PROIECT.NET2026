import { ApiError, fetchWithSession, getJson, postJson } from "./client";

export const MAX_COMMENT_LENGTH = 500;

export interface DishReview {
  id: string;
  rating: number;
  comment: string | null;
  createdAt: string;
}

export interface DishReviewsPage {
  items: DishReview[];
  averageRating: number | null;
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface MyReview extends DishReview {
  menuItemId: string;
}

export function getDishReviews(
  menuItemId: string,
  page: number,
): Promise<DishReviewsPage> {
  return getJson<DishReviewsPage>(
    `/api/v1/menu-items/${encodeURIComponent(menuItemId)}/reviews?page=${page}&pageSize=5`,
  );
}

export async function getMyReviews(
  accessToken: string,
  signal?: AbortSignal,
): Promise<MyReview[]> {
  const response = await fetchWithSession("/api/v1/reviews/mine", {
    headers: { Authorization: `Bearer ${accessToken}` },
    signal,
  }, accessToken);

  if (!response.ok) {
    throw new ApiError("Review-urile tale nu au putut fi încărcate.", response.status);
  }

  return ((await response.json()) as { items: MyReview[] }).items;
}

export function createReview(
  accessToken: string,
  menuItemId: string,
  rating: number,
  comment: string,
): Promise<MyReview> {
  return postJson<MyReview>(
    `/api/v1/menu-items/${encodeURIComponent(menuItemId)}/reviews`,
    { rating, comment: comment.trim() || null },
    accessToken,
  );
}
