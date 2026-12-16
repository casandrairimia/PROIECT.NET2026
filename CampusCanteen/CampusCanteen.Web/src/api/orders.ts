import { postJson } from "./client";

export interface PlaceOrderRequest {
  dailyMenuId: string;
  pickupStartsAt: string;
  pickupEndsAt: string;
  allergenConfirmation?: string;
  lines: {
    dailyMenuEntryId: string;
    quantity: number;
  }[];
}

export interface PlaceOrderResponse {
  orderId: string;
  pickupCode: string;
}

export function placeOrder(
  accessToken: string,
  request: PlaceOrderRequest,
  idempotencyKey: string,
): Promise<PlaceOrderResponse> {
  // A retry of the same order sends the same key, so the API does not place it twice.
  return postJson<PlaceOrderResponse>("/api/v1/orders", request, accessToken, {
    "Idempotency-Key": idempotencyKey,
  });
}
