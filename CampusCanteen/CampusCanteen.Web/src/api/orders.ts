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
}

export function placeOrder(
  accessToken: string,
  request: PlaceOrderRequest,
): Promise<PlaceOrderResponse> {
  return postJson<PlaceOrderResponse>("/api/v1/orders", request, accessToken);
}
