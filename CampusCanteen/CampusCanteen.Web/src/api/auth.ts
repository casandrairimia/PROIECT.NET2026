import { postJson } from "./client";

export interface LoginResponse {
  challengeId: string;
  expiresAt: string;
}

export interface RegisterResponse {
  studentId: string;
  emailVerified: boolean;
  verificationChallengeId: string;
  verificationExpiresAt: string;
}

export interface VerifyLoginResponse {
  accessToken: string;
}

export interface ResendOtpResponse {
  challengeId: string;
  expiresAt: string;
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

export function verifyEmail(challengeId: string, code: string): Promise<void> {
  return postJson<void>("/api/v1/auth/verify-email", { challengeId, code });
}

export function verifyLogin(
  challengeId: string,
  code: string,
): Promise<VerifyLoginResponse> {
  return postJson<VerifyLoginResponse>("/api/v1/auth/login/verify", {
    challengeId,
    code,
  });
}

export interface ForgotPasswordResponse {
  challengeId: string;
  expiresAt: string;
}

export function forgotPassword(email: string): Promise<ForgotPasswordResponse> {
  return postJson<ForgotPasswordResponse>("/api/v1/auth/password/forgot", {
    email,
  });
}

export function resetPassword(
  challengeId: string,
  code: string,
  newPassword: string,
): Promise<void> {
  return postJson<void>("/api/v1/auth/password/reset", {
    challengeId,
    code,
    newPassword,
  });
}

export function resendOtp(challengeId: string): Promise<ResendOtpResponse> {
  return postJson<ResendOtpResponse>("/api/v1/auth/resend-code", {
    challengeId,
  });
}