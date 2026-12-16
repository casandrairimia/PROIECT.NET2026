import { useFavorites } from "./menu/useFavorites";
import { useCallback, useEffect, useState, type FormEvent } from "react";
import MenuPage from "./MenuPage";
import OrderHistoryPage from "./OrderHistoryPage";
import ProfilePage from "./ProfilePage";
import NotificationsPage from "./NotificationsPage";
import KitchenPage from "./KitchenPage";
import ForecastPage from "./ForecastPage";
import DailyReportPage from "./DailyReportPage";
import CampusNavigation, {
  type CampusNavigationContext,
  type MainNavigationPage,
} from "./CampusNavigation";
import { ApiError, SESSION_EXPIRED_EVENT } from "./api/client";
import { ActionButton, FeedbackMessage, FormField, PageTransition } from "./components/Ui";
import {
  forgotPassword,
  login,
  register,
  resendOtp,
  resetPassword,
  verifyEmail,
} from "./api/auth";

type AppPage =
  | "menu"
  | "login"
  | "register"
  | "verify-email"
  | "forgot-password"
  | "reset-password"
  | "history"
  | "profile"
  | "notifications"
  | "kitchen"
  | "forecast"
  | "daily-report";

function getAuthMessageKind(message: string): "info" | "success" | "error" {
  if (!message) return "info";
  if (/^(Email confirmat|Contul este verificat|Cont creat|Am trimis un cod|Parola a fost schimbată)/.test(message)) return "success";
  if (/^Dacă adresa are un cont/.test(message)) return "info";
  return "error";
}

function getRateLimitMessage(retryAfterSeconds?: number): string {
  if (!retryAfterSeconds || retryAfterSeconds <= 0) {
    return "Ai făcut prea multe încercări. Încearcă din nou mai târziu.";
  }

  const minutes = Math.ceil(retryAfterSeconds / 60);
  const wait = retryAfterSeconds < 60
    ? `${retryAfterSeconds} ${retryAfterSeconds === 1 ? "secundă" : "secunde"}`
    : `${minutes} ${minutes === 1 ? "minut" : "minute"}`;
  return `Ai făcut prea multe încercări. Încearcă din nou peste ${wait}.`;
}

function tokenHasKitchenStaffRole(token: string): boolean {
  try {
    const payloadPart = token.split(".")[1];
    if (!payloadPart) return false;
    const base64 = payloadPart.replace(/-/g, "+").replace(/_/g, "/");
    const payload = JSON.parse(window.atob(base64.padEnd(Math.ceil(base64.length / 4) * 4, "="))) as { role?: unknown };
    return payload.role === "KitchenStaff";
  } catch {
    return false;
  }
}

function getTokenExpiration(token: string): number | null {
  try {
    const payloadPart = token.split(".")[1];
    if (!payloadPart) return null;
    const base64 = payloadPart.replace(/-/g, "+").replace(/_/g, "/");
    const payload = JSON.parse(
      window.atob(base64.padEnd(Math.ceil(base64.length / 4) * 4, "=")),
    ) as { exp?: unknown };
    return typeof payload.exp === "number" ? payload.exp * 1000 : null;
  } catch {
    return null;
  }
}

function BrandMark() {
  return (
    <span aria-hidden="true" className="brand-mark">
      <svg fill="none" viewBox="0 0 24 24">
        <path d="M7 3v7m4-7v7M7 7h4m-2 0v14M17 3v18m0-18c-2 2-3 5-3 8h3" />
      </svg>
    </span>
  );
}

function MailIcon() {
  return (
    <svg aria-hidden="true" className="field-icon" fill="none" viewBox="0 0 24 24">
      <rect height="14" rx="2" width="18" x="3" y="5" />
      <path d="m4 7 8 6 8-6" />
    </svg>
  );
}

function LockIcon() {
  return (
    <svg aria-hidden="true" className="field-icon" fill="none" viewBox="0 0 24 24">
      <rect height="11" rx="2" width="16" x="4" y="10" />
      <path d="M8 10V7a4 4 0 0 1 8 0v3" />
    </svg>
  );
}

export default function App() {
  const [page, setPage] = useState<AppPage>("menu");
  const [passwordVisible, setPasswordVisible] = useState(false);
  const [message, setMessage] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [accessToken, setAccessToken] = useState(
    () => sessionStorage.getItem("campusCanteenAccessToken") ?? "",
  );
  const [session, setSession] = useState<{ accessToken: string; email: string } | null>(() => {
    const token = sessionStorage.getItem("campusCanteenAccessToken");
    return token ? { accessToken: token, email: "" } : null;
  });
  const [reorderOrderId, setReorderOrderId] = useState<string | null>(null);
  const [pendingEmail, setPendingEmail] = useState("");
  const [pendingChallengeId, setPendingChallengeId] = useState("");
  const [notificationOrderId, setNotificationOrderId] = useState<string | null>(null);
  const isKitchenStaff = tokenHasKitchenStaffRole(accessToken);

  function changePage(nextPage: AppPage) {
    setPage(nextPage);
    setPasswordVisible(false);
    setMessage("");
  }

  const handleReorder = useCallback((orderId: string) => {
    setReorderOrderId(orderId);
    setPage("menu");
    setPasswordVisible(false);
    setMessage("");
  }, []);

  const clearReorder = useCallback(() => setReorderOrderId(null), []);
  const handleSessionExpired = useCallback(() => {
    if (!sessionStorage.getItem("campusCanteenAccessToken")) return;
    sessionStorage.removeItem("campusCanteenAccessToken");
    setAccessToken("");
    setSession(null);
    setMessage("Sesiunea a expirat. Autentifică-te din nou.");
    setPage("login");
  }, []);
  const favorites = useFavorites(isKitchenStaff ? "" : accessToken, handleSessionExpired);

  useEffect(() => {
    window.addEventListener(SESSION_EXPIRED_EVENT, handleSessionExpired);
    return () => window.removeEventListener(SESSION_EXPIRED_EVENT, handleSessionExpired);
  }, [handleSessionExpired]);

  useEffect(() => {
    if (!accessToken) return;
    const expiresAt = getTokenExpiration(accessToken);
    if (expiresAt === null) return;

    let timerId: number | undefined;
    const checkExpiration = () => {
      const remaining = expiresAt - Date.now();
      if (remaining <= 0) {
        handleSessionExpired();
        return;
      }
      if (timerId !== undefined) window.clearTimeout(timerId);
      timerId = window.setTimeout(checkExpiration, Math.min(remaining, 2_147_000_000));
    };
    const checkWhenVisible = () => {
      if (document.visibilityState === "visible") checkExpiration();
    };

    checkExpiration();
    document.addEventListener("visibilitychange", checkWhenVisible);
    return () => {
      if (timerId !== undefined) window.clearTimeout(timerId);
      document.removeEventListener("visibilitychange", checkWhenVisible);
    };
  }, [accessToken, handleSessionExpired]);

  function handleSignOut() {
    sessionStorage.removeItem("campusCanteenAccessToken");
    setAccessToken("");
    setSession(null);
    changePage("menu");
  }
  const navigation: CampusNavigationContext = {
    accessToken,
    isKitchenStaff,
    onNavigate: (nextPage: MainNavigationPage) => {
      changePage(nextPage === "account" ? "login" : nextPage);
    },
    onSignOut: handleSignOut,
  };

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);

    if (page === "forgot-password" || page === "reset-password") {
      await handlePasswordReset(formData);
      return;
    }

    if (page === "verify-email") {
      const code = String(formData.get("otpCode") ?? "").trim();
      if (!pendingChallengeId) {
        setMessage("Lipsește codul de verificare. Reia procesul de autentificare.");
        return;
      }

      setIsSubmitting(true);
      setMessage("");
      try {
        await verifyEmail(pendingChallengeId, code);
        setPage("login");
        setMessage("Email confirmat. Acum te poți autentifica.");
      } catch (error) {
        setMessage(
          error instanceof TypeError
            ? "Nu s-a putut contacta API-ul. Verifică dacă serverul rulează."
            : error instanceof ApiError
              ? error.message
              : error instanceof Error
                ? error.message
                : "A apărut o eroare neașteptată.",
        );
      } finally {
        setIsSubmitting(false);
      }
      return;
    }
    const email = String(formData.get("email") ?? "").trim();
    const password = String(formData.get("password") ?? "");


    if (
      page === "register" &&
      password !== formData.get("confirmPassword")
    ) {
      setMessage("Parolele nu coincid. Verifică-le și încearcă din nou.");
      return;
    }

    setIsSubmitting(true);
    setMessage("");
    try {
      if (page === "register") {
        const response = await register(email, password);
        setPendingEmail(email);
        if (response.emailVerified) {
          setPage("login");
          setMessage("Contul este verificat. Autentifică-te pentru a continua.");
        } else {
          setPendingChallengeId(response.verificationChallengeId);
          setPage("verify-email");
          setMessage("Cont creat. Introdu codul OTP trimis pe email.");
        }
      } else {
        const response = await login(email, password);
        sessionStorage.setItem("campusCanteenAccessToken", response.accessToken);
        setAccessToken(response.accessToken);
        setSession({ accessToken: response.accessToken, email });
        changePage("menu");
      }
    } catch (error) {
      setMessage(
        error instanceof TypeError
          ? "Nu s-a putut contacta API-ul. Verifică dacă serverul rulează."
          : error instanceof ApiError
            ? page === "login" && error.status === 429
              ? getRateLimitMessage(error.retryAfterSeconds)
              : error.message
            : error instanceof Error
              ? error.message
              : "A apărut o eroare neașteptată.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handlePasswordReset(formData: FormData) {
    if (page === "reset-password") {
      if (!pendingChallengeId) {
        setMessage("Lipsește codul de resetare. Cere un cod nou.");
        return;
      }
      if (formData.get("newPassword") !== formData.get("confirmNewPassword")) {
        setMessage("Parolele nu coincid. Verifică-le și încearcă din nou.");
        return;
      }
    }

    setIsSubmitting(true);
    setMessage("");
    try {
      if (page === "forgot-password") {
        const email = String(formData.get("email") ?? "").trim();
        const response = await forgotPassword(email);
        setPendingEmail(email);
        setPendingChallengeId(response.challengeId);
        setPasswordVisible(false);
        setPage("reset-password");
        setMessage("Dacă adresa are un cont confirmat, am trimis pe email un cod de resetare.");
      } else {
        await resetPassword(
          pendingChallengeId,
          String(formData.get("otpCode") ?? "").trim(),
          String(formData.get("newPassword") ?? ""),
        );
        setPendingChallengeId("");
        setPasswordVisible(false);
        setPage("login");
        setMessage("Parola a fost schimbată. Te poți autentifica cu parola nouă.");
      }
    } catch (error) {
      setMessage(
        error instanceof TypeError
          ? "Nu s-a putut contacta API-ul. Verifică dacă serverul rulează."
          : error instanceof Error
            ? error.message
            : "A apărut o eroare neașteptată.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  async function handleResendCode() {
    if (!pendingChallengeId) return;
    setIsSubmitting(true);
    setMessage("");
    try {
      const response = await resendOtp(pendingChallengeId);
      setPendingChallengeId(response.challengeId);
      setMessage("Am trimis un cod nou pe email.");
    } catch (error) {
      setMessage(
        error instanceof TypeError
          ? "Nu s-a putut contacta API-ul. Verifică dacă serverul rulează."
          : error instanceof ApiError
            ? error.message
            : error instanceof Error
              ? error.message
              : "Codul nu a putut fi retrimis.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }
  if (isKitchenStaff) {
    const staffPage = page === "forecast" || page === "daily-report" ? page : "kitchen";
    return (
      <PageTransition key={staffPage}>
      <main className={`${staffPage}-page`}>
        <header className="kitchen-header">
          <a className="brand" href="#bucatarie" onClick={(event) => { event.preventDefault(); changePage("kitchen"); }}>
            <BrandMark /><span>Cantina Campus</span>
          </a>
          <CampusNavigation activePage={staffPage} {...navigation} />
        </header>
        {staffPage === "kitchen" && <KitchenPage accessToken={accessToken} />}
        {staffPage === "forecast" && <ForecastPage accessToken={accessToken} />}
        {staffPage === "daily-report" && <DailyReportPage accessToken={accessToken} />}
      </main>
      </PageTransition>
    );
  }

  return (
    <>
      <PageTransition>
      <div aria-hidden={page !== "menu"} className={`menu-view ${page === "menu" ? "is-active" : ""}`}>
      <MenuPage
        favorites={favorites}
        accessToken={accessToken}
        reorderOrderId={reorderOrderId}
        onReorderHandled={clearReorder}
        navigation={navigation}
        onSessionExpired={handleSessionExpired}
      />
      </div>

      {page === "history" && (
        <OrderHistoryPage
          // Remount per account, so no orders, reviews or drafts carry over.
          key={accessToken}
          accessToken={accessToken}
          focusOrderId={notificationOrderId}
          navigation={navigation}
          onReorder={handleReorder}
        />
      )}
      {page === "profile" && (
        <ProfilePage
          favorites={favorites}
          session={session}
          navigation={navigation}
        />
      )}
      {page === "notifications" && (
        <NotificationsPage
          accessToken={accessToken}
          navigation={navigation}
          onOpenAccount={() => changePage("login")}
          onOpenOrder={(orderId) => {
            setNotificationOrderId(orderId);
            changePage("history");
          }}
          onSessionExpired={handleSessionExpired}
        />
      )}

      {(page === "login" ||
        page === "register" ||
        page === "verify-email" ||
        page === "forgot-password" ||
        page === "reset-password") && (

    <main className="auth-page" key={page}>
      <header className="site-header menu-header">
        <a
          aria-label="Cantina Campus"
          className="brand"
          href="/"
          onClick={(event) => {
            event.preventDefault();
            changePage("menu");
          }}
        >
          <BrandMark />
          <span>Cantina Campus</span>
        </a>
        <CampusNavigation activePage="account" {...navigation} />
      </header>

      <section aria-labelledby="page-title" className="auth-content">
        <div className="hero-copy">
          <h1 id="page-title">
            Poftă bună.<br />
            <span>Fără coadă.</span>
          </h1>
        </div>

        <section
          aria-labelledby="form-title"
          className={`auth-card ${page === "register" ? "auth-card-register" : ""}`}
        >
          <div className="card-accent" />
          <div className="card-brand-row">
            <BrandMark />
          </div>

          <div className="form-heading">
            <h2 id="form-title">
              {page === "verify-email"
                ? "Verifică adresa de email"
                : page === "forgot-password"
                  ? "Ai uitat parola"
                  : page === "reset-password"
                    ? "Alege o parolă nouă"
                    : page === "login"
                      ? "Bine ai revenit"
                      : "Creează-ți cont"}
              <span>{page === "forgot-password" ? "?" : "."}</span>
            </h2>
            <p>
              {page === "verify-email" || page === "reset-password"
                ? `Cod trimis la ${pendingEmail}.`
                : page === "forgot-password"
                  ? "Îți trimitem pe email un cod pentru resetarea parolei."
                  : page === "login"
                    ? "Intră în contul tău de student."
                    : "Folosește datele contului tău instituțional."}
            </p>
          </div>

          <form className="auth-form" onSubmit={handleSubmit}>
            {page === "reset-password" ? (
              <>
                <div className="form-field">
                  <label htmlFor="otp-code">Cod de resetare</label>
                  <div className="input-wrap">
                    <input
                      autoComplete="one-time-code"
                      id="otp-code"
                      inputMode="numeric"
                      maxLength={6}
                      name="otpCode"
                      pattern="[0-9]{6}"
                      placeholder="Introdu codul din 6 cifre"
                      required
                      type="text"
                    />
                  </div>
                </div>

                <FormField id="newPassword" label="Parolă nouă">
                  <div className="input-wrap">
                    <LockIcon />
                    <input
                      autoComplete="new-password"
                      id="newPassword"
                      name="newPassword"
                      placeholder="Introdu parola nouă"
                      required
                      maxLength={128}
                      minLength={12}
                      type={passwordVisible ? "text" : "password"}
                    />
                    <button
                      aria-label={passwordVisible ? "Ascunde parola" : "Afișează parola"}
                      aria-pressed={passwordVisible}
                      className="password-toggle"
                      onClick={() => setPasswordVisible((visible) => !visible)}
                      type="button"
                    >
                      {passwordVisible ? "Ascunde" : "Arată"}
                    </button>
                  </div>
                </FormField>

                <FormField id="confirmNewPassword" label="Confirmă parola nouă">
                  <div className="input-wrap">
                    <LockIcon />
                    <input
                      autoComplete="new-password"
                      id="confirmNewPassword"
                      name="confirmNewPassword"
                      placeholder="Introdu parola nouă din nou"
                      required
                      type={passwordVisible ? "text" : "password"}
                    />
                  </div>
                </FormField>

                <p className="field-hint">
                  Parola trebuie să aibă 12–128 de caractere, cel puțin o majusculă și un caracter special.
                </p>
                <ActionButton appearance="secondary" className="secondary-button" disabled={isSubmitting} onClick={() => void handleResendCode()} type="button">
                  Retrimite codul
                </ActionButton>
                <ActionButton className="text-button" onClick={() => changePage("login")} type="button">
                  Înapoi la autentificare
                </ActionButton>
              </>
            ) : page === "forgot-password" ? (
              <>
                <FormField id="email" label="Email instituțional">
                  <div className="input-wrap">
                    <MailIcon />
                    <input
                      autoComplete="email"
                      defaultValue={pendingEmail}
                      id="email"
                      name="email"
                      placeholder="nume@student.uaic.ro"
                      required
                      type="email"
                    />
                  </div>
                </FormField>
                <ActionButton className="text-button" onClick={() => changePage("login")} type="button">
                  Înapoi la autentificare
                </ActionButton>
              </>
            ) : page === "verify-email" ? (
              <div className="form-field">
                <label htmlFor="otp-code">Cod de verificare</label>
                <div className="input-wrap">
                  <input
                    autoComplete="one-time-code"
                    id="otp-code"
                    inputMode="numeric"
                    maxLength={6}
                    name="otpCode"
                    pattern="[0-9]{6}"
                    placeholder="Introdu codul din 6 cifre"
                    required
                    type="text"
                  />
                </div>
                <p className="otp-note">Codul este valabil pentru perioada afișată în email. Dacă a expirat, poți solicita altul.</p>
                <ActionButton appearance="secondary" className="secondary-button" disabled={isSubmitting} onClick={() => void handleResendCode()} type="button">
                  Retrimite codul
                </ActionButton>
                <ActionButton className="text-button" onClick={() => changePage("login")} type="button">
                  Înapoi la autentificare
                </ActionButton>
              </div>
            ) : (
              <>
                <FormField id="email" label="Email instituțional">
                  <div className="input-wrap">
                    <MailIcon />
                    <input
                      autoComplete="email"
                      id="email"
                      name="email"
                      placeholder="nume@student.uaic.ro"
                      required
                      type="email"
                    />
                  </div>
                </FormField>

                <FormField id="password" label="Parolă">
                  <div className="input-wrap">
                    <LockIcon />
                    <input
                      autoComplete={page === "login" ? "current-password" : "new-password"}
                      id="password"
                      name="password"
                      placeholder="Introdu parola"
                      required
                      maxLength={128}
                      minLength={page === "register" ? 12 : undefined}
                      type={passwordVisible ? "text" : "password"}
                    />
                    <button
                      aria-label={passwordVisible ? "Ascunde parola" : "Afișează parola"}
                      aria-pressed={passwordVisible}
                      className="password-toggle"
                      onClick={() => setPasswordVisible((visible) => !visible)}
                      type="button"
                    >
                      {passwordVisible ? "Ascunde" : "Arată"}
                    </button>
                  </div>
                </FormField>

                {page === "login" && (
                  <ActionButton className="text-button" onClick={() => changePage("forgot-password")} type="button">
                    Ai uitat parola?
                  </ActionButton>
                )}

                {page === "register" && (
                  <FormField id="confirmPassword" label="Confirmă parola">
                    <div className="input-wrap">
                      <LockIcon />
                      <input
                        autoComplete="new-password"
                        id="confirmPassword"
                        name="confirmPassword"
                        placeholder="Introdu parola din nou"
                        required
                        type={passwordVisible ? "text" : "password"}
                      />
                    </div>
                  </FormField>
                )}
              </>
            )}

            {page === "register" && (
              <>
                <p className="field-hint">
                  Parola trebuie să aibă 12–128 de caractere, cel puțin o majusculă și un caracter special.
                </p>
                <p className="otp-note">
                  Folosește o adresă @student.uaic.ro. După înregistrare, confirmă adresa cu codul OTP primit pe email.
                </p>
              </>
            )}

            <ActionButton appearance="primary" className="submit-button" disabled={isSubmitting} type="submit">
              <span>
                {isSubmitting
                  ? "Se procesează..."
                  : page === "verify-email"
                    ? "Verifică emailul"
                    : page === "forgot-password"
                      ? "Trimite codul"
                      : page === "reset-password"
                        ? "Schimbă parola"
                        : page === "login"
                          ? "Intră în cont"
                          : "Creează cont"}
              </span>
              <span aria-hidden="true" className="button-arrow">⟶</span>
            </ActionButton>
          </form>

          <FeedbackMessage className="form-message" kind={getAuthMessageKind(message)}>{message}</FeedbackMessage>

          {(page === "login" || page === "register") && (
            <p className="switch-page">
              {page === "login" ? "Nu ai încă un cont?" : "Ai deja un cont?"}
              <ActionButton
                onClick={() => changePage(page === "login" ? "register" : "login")}
                type="button"
              >
                {page === "login" ? "Creează cont" : "Intră în cont"}
              </ActionButton>
            </p>
          )}
        </section>

        <footer className="page-footer">
          © {new Date().getFullYear()} Cantina Campus
        </footer>
      </section>
    </main>
      )}
      </PageTransition>
    </>
  );
}
