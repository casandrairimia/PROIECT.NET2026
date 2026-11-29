import { useCallback, useState, type FormEvent } from "react";
import MenuPage from "./MenuPage";
import OrderHistoryPage from "./OrderHistoryPage";
import ProfilePage from "./ProfilePage";
import KitchenPage from "./KitchenPage";
import ForecastPage from "./ForecastPage";
import DailyReportPage from "./DailyReportPage";
import NotificationsPage from "./NotificationsPage";
import { ApiError } from "./api/client";
import {
  login,
  register,
  resendOtp,
  verifyEmail,
  verifyLogin,
} from "./api/auth";

type AppPage =
  | "menu"
  | "login"
  | "register"
  | "verify-email"
  | "verify-login"
  | "history"
  | "profile"
  | "notifications"
  | "kitchen"
  | "forecast"
  | "daily-report";

function tokenHasKitchenStaffRole(token: string): boolean {
  try {
    const payloadPart = token.split(".")[1];
    if (!payloadPart) return false;
    const base64 = payloadPart.replace(/-/g, "+").replace(/_/g, "/");
    const payload = JSON.parse(
      window.atob(base64.padEnd(Math.ceil(base64.length / 4) * 4, "=")),
    ) as { role?: unknown };
    return payload.role === "KitchenStaff";
  } catch {
    return false;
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
    <svg
      aria-hidden="true"
      className="field-icon"
      fill="none"
      viewBox="0 0 24 24"
    >
      <rect height="14" rx="2" width="18" x="3" y="5" />
      <path d="m4 7 8 6 8-6" />
    </svg>
  );
}

function LockIcon() {
  return (
    <svg
      aria-hidden="true"
      className="field-icon"
      fill="none"
      viewBox="0 0 24 24"
    >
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
  const [session, setSession] = useState<{
    accessToken: string;
    email: string;
  } | null>(() => {
    const token = sessionStorage.getItem("campusCanteenAccessToken");
    return token ? { accessToken: token, email: "" } : null;
  });
  const [reorderOrderId, setReorderOrderId] = useState<string | null>(null);
  const [pendingEmail, setPendingEmail] = useState("");
  const [pendingChallengeId, setPendingChallengeId] = useState("");
  const isKitchenStaff = tokenHasKitchenStaffRole(accessToken);
  const [notificationOrderId, setNotificationOrderId] = useState<string | null>(
    null,
  );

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
    sessionStorage.removeItem("campusCanteenAccessToken");
    setAccessToken("");
    setSession(null);
    setMessage("Sesiunea a expirat. Autentifică-te din nou.");
    setPage("login");
  }, []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);

    if (page === "verify-email" || page === "verify-login") {
      const code = String(formData.get("otpCode") ?? "").trim();
      if (!pendingChallengeId) {
        setMessage(
          "Lipsește codul de verificare. Reia procesul de autentificare.",
        );
        return;
      }

      setIsSubmitting(true);
      setMessage("");
      try {
        if (page === "verify-email") {
          await verifyEmail(pendingChallengeId, code);
          setPage("login");
          setMessage("Email confirmat. Acum te poți autentifica.");
        } else {
          const response = await verifyLogin(pendingChallengeId, code);
          sessionStorage.setItem(
            "campusCanteenAccessToken",
            response.accessToken,
          );
          setAccessToken(response.accessToken);
          setSession({
            accessToken: response.accessToken,
            email: pendingEmail,
          });
          changePage("menu");
        }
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

    if (page === "register" && password !== formData.get("confirmPassword")) {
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
          setMessage(
            "Contul este verificat. Autentifică-te pentru a continua.",
          );
        } else {
          setPendingChallengeId(response.verificationChallengeId);
          setPage("verify-email");
          setMessage("Cont creat. Introdu codul OTP trimis pe email.");
        }
      } else {
        const response = await login(email, password);
        setPendingEmail(email);
        setPendingChallengeId(response.challengeId);
        setPage("verify-login");
        setMessage("Introdu codul de autentificare trimis pe email.");
      }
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

  return (
    <>
      <div hidden={page !== "menu"}>
        <MenuPage
          accessToken={accessToken}
          reorderOrderId={reorderOrderId}
          onReorderHandled={clearReorder}
          onOpenAccount={() => changePage("login")}
          onOpenHistory={() => changePage("history")}
          onOpenNotifications={() => changePage("notifications")}
          onOpenProfile={() => changePage("profile")}
          onOpenKitchen={() => changePage("kitchen")}
          onOpenForecast={() => changePage("forecast")}
          onOpenDailyReport={() => changePage("daily-report")}
          isKitchenStaff={isKitchenStaff}
          onSessionExpired={handleSessionExpired}
          onSignOut={() => {
            sessionStorage.removeItem("campusCanteenAccessToken");
            setAccessToken("");
            setSession(null);
            changePage("menu");
          }}
        />
      </div>

      {(page === "kitchen" || page === "forecast" || page === "daily-report") &&
        (isKitchenStaff ? (
          page === "kitchen" ? (
            <KitchenPage
              accessToken={accessToken}
              onBackToMenu={() => changePage("menu")}
            />
          ) : page === "forecast" ? (
            <ForecastPage
              accessToken={accessToken}
              onBackToMenu={() => changePage("menu")}
            />
          ) : (
            <DailyReportPage
              accessToken={accessToken}
              onBackToMenu={() => changePage("menu")}
            />
          )
        ) : (
          <main className="auth-page">
            <section className="forecast-message">
              <strong>Acces rezervat personalului bucatariei.</strong>
              <button
                className="account-button"
                onClick={() => changePage("menu")}
                type="button"
              >
                Inapoi la meniu
              </button>
            </section>
          </main>
        ))}
      {page === "history" && (
        <OrderHistoryPage
          accessToken={accessToken}
          focusOrderId={notificationOrderId}
          onBackToMenu={() => changePage("menu")}
          onOpenAccount={() => changePage("login")}
          onOpenNotifications={() => changePage("notifications")}
          onOpenProfile={() => changePage("profile")}
          onReorder={handleReorder}
        />
      )}
      {page === "profile" && (
        <ProfilePage
          session={session}
          onBackToMenu={() => changePage("menu")}
          onOpenAccount={() => changePage("login")}
          onOpenHistory={() => changePage("history")}
          onOpenNotifications={() => changePage("notifications")}
        />
      )}
      {page === "notifications" && (
        <NotificationsPage
          accessToken={accessToken}
          onBackToMenu={() => changePage("menu")}
          onOpenAccount={() => changePage("login")}
          onOpenHistory={() => changePage("history")}
          onOpenOrder={(orderId) => {
            setNotificationOrderId(orderId);
            changePage("history");
          }}
          onOpenProfile={() => changePage("profile")}
          onSessionExpired={handleSessionExpired}
        />
      )}

      {(page === "login" ||
        page === "register" ||
        page === "verify-email" ||
        page === "verify-login") && (
        <main className="auth-page">
          <header className="site-header">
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
            <nav aria-label="Navigare principală" className="menu-nav">
              <button
                className="account-button"
                onClick={() => changePage("menu")}
                type="button"
              >
                Meniu
              </button>
              <button
                className="account-button"
                onClick={() => changePage("history")}
                type="button"
              >
                Istoricul comenzilor
              </button>
              <button
                className="account-button"
                onClick={() => changePage("profile")}
                type="button"
              >
                Profil și preferințe
              </button>
              <a
                aria-current="page"
                className="menu-nav-active"
                href="#account"
                onClick={(event) => event.preventDefault()}
              >
                Contul meu
              </a>
            </nav>
          </header>

          <section aria-labelledby="page-title" className="auth-content">
            <div className="hero-copy">
              <h1 id="page-title">
                Poftă bună.
                <br />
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
                    : page === "verify-login"
                      ? "Confirmă autentificarea"
                      : page === "login"
                        ? "Bine ai revenit"
                        : "Creează-ți cont"}
                  <span>.</span>
                </h2>
                <p>
                  {page === "verify-email" || page === "verify-login"
                    ? `Cod trimis la ${pendingEmail}.`
                    : page === "login"
                      ? "Intră în contul tău de student."
                      : "Folosește datele contului tău instituțional."}
                </p>
              </div>

              <form className="auth-form" onSubmit={handleSubmit}>
                {page === "verify-email" || page === "verify-login" ? (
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
                    <p className="otp-note">
                      Codul este valabil pentru perioada afișată în email. Dacă
                      a expirat, poți solicita altul.
                    </p>
                    <button
                      className="secondary-button"
                      disabled={isSubmitting}
                      onClick={() => void handleResendCode()}
                      type="button"
                    >
                      Retrimite codul
                    </button>
                  </div>
                ) : (
                  <>
                    <div className="form-field">
                      <label htmlFor="email">Email instituțional</label>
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
                    </div>

                    <div className="form-field">
                      <label htmlFor="password">Parolă</label>
                      <div className="input-wrap">
                        <LockIcon />
                        <input
                          autoComplete={
                            page === "login"
                              ? "current-password"
                              : "new-password"
                          }
                          id="password"
                          name="password"
                          placeholder="Introdu parola"
                          required
                          maxLength={128}
                          minLength={page === "register" ? 12 : undefined}
                          type={passwordVisible ? "text" : "password"}
                        />
                        <button
                          aria-label={
                            passwordVisible
                              ? "Ascunde parola"
                              : "Afișează parola"
                          }
                          aria-pressed={passwordVisible}
                          className="password-toggle"
                          onClick={() =>
                            setPasswordVisible((visible) => !visible)
                          }
                          type="button"
                        >
                          {passwordVisible ? "Ascunde" : "Arată"}
                        </button>
                      </div>
                    </div>

                    {page === "register" && (
                      <div className="form-field">
                        <label htmlFor="confirmPassword">Confirmă parola</label>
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
                      </div>
                    )}

                    {page === "register" && (
                      <>
                        <p className="field-hint">
                          Parola trebuie să aibă 12–128 de caractere, cel puțin
                          o majusculă și un caracter special.
                        </p>
                        <p className="otp-note">
                          Folosește o adresă @student.uaic.ro. După
                          înregistrare, confirmă adresa cu codul OTP primit pe
                          email.
                        </p>
                      </>
                    )}
                  </>
                )}

                <button
                  className="submit-button"
                  disabled={isSubmitting}
                  type="submit"
                >
                  <span>
                    {isSubmitting
                      ? "Se procesează..."
                      : page === "verify-email"
                        ? "Verifică emailul"
                        : page === "verify-login"
                          ? "Confirmă autentificarea"
                          : page === "login"
                            ? "Intră în cont"
                            : "Creează cont"}
                  </span>
                  <span aria-hidden="true" className="button-arrow">
                    ⟶
                  </span>
                </button>
              </form>

              <p aria-live="polite" className="form-message">
                {message}
              </p>

              <p className="switch-page">
                {page === "login" ? "Nu ai încă un cont?" : "Ai deja un cont?"}
                <button
                  onClick={() =>
                    changePage(page === "login" ? "register" : "login")
                  }
                  type="button"
                >
                  {page === "login" ? "Creează cont" : "Intră în cont"}
                </button>
              </p>
            </section>

            <footer className="page-footer">
              © {new Date().getFullYear()} Cantina Campus
            </footer>
          </section>
        </main>
      )}
    </>
  );
}
