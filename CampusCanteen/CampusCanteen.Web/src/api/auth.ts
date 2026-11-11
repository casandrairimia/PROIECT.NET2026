import { postJson } from "./client";

export interface LoginResponse {
  accessToken: string;
}

export interface RegisterResponse {
  studentId: string;
  emailVerified: boolean;
}

export function login(email: string, password: string): Promise<LoginResponse> {
  return postJson<LoginResponse>("/api/v1/auth/login", { email, password });
}

export function register(
  email: string,
  password: string,
): Promise<RegisterResponse> {
  return postJson<RegisterResponse>("/api/v1/auth/register", {
    email,
    password,
  });
}
