import { useCallback, useState, type FormEvent } from "react";
import MenuPage from "./MenuPage";
import OrderHistoryPage from "./OrderHistoryPage";
import ProfilePage from "./ProfilePage";
import KitchenPage from "./KitchenPage";
import ForecastPage from "./ForecastPage";
import DailyReportPage from "./DailyReportPage";
import { ApiError } from "./api/client";
import { login, register, verifyEmail, verifyLogin } from "./api/auth";

type AppPage = "menu" | "login" | "register" | "history" | "profile" | "kitchen" | "forecast" | "daily-report";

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
  const [verificationChallenge, setVerificationChallenge] = useState<{ challengeId: string; email: string } | null>(null);
  const [loginChallenge, setLoginChallenge] = useState<{ challengeId: string; email: string } | null>(null);
  const [accessToken, setAccessToken] = useState(
    () => sessionStorage.getItem("campusCanteenAccessToken") ?? "",
  );
  const [session, setSession] = useState<{ accessToken: string; email: string } | null>(() => {
    const token = sessionStorage.getItem("campusCanteenAccessToken");
    return token ? { accessToken: token, email: "" } : null;
  });
  const [reorderOrderId, setReorderOrderId] = useState<string | null>(null);
  const isKitchenStaff = tokenHasKitchenStaffRole(accessToken);

  function changePage(nextPage: AppPage) {
    setPage(nextPage);
    setPasswordVisible(false);
    setVerificationChallenge(null);
    setLoginChallenge(null);
    setMessage("");
  }

  const handleReorder = useCallback((orderId: string) => {
    setReorderOrderId(orderId);
    setPage("menu");
    setPasswordVisible(false);
    setMessage("");
  }, []);

  const clearReorder = useCallback(() => setReorderOrderId(null), []);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    const email = verificationChallenge?.email ?? loginChallenge?.email ?? String(formData.get("email") ?? "").trim();
    const password = String(formData.get("password") ?? "");

   
    if (
      page === "register" && !verificationChallenge &&
      password !== formData.get("confirmPassword")
    ) {
      setMessage("Parolele nu coincid. Verifică-le și încearcă din nou.");
      return;
    }

    setIsSubmitting(true);
    setMessage("");
    try {
      if (page === "register" && verificationChallenge) {
        const code = String(formData.get("code") ?? "").trim();
        await verifyEmail(verificationChallenge.challengeId, code);
        setVerificationChallenge(null);
        setPage("login");
        setMessage("Adresa de email a fost confirmată. Autentifică-te pentru a continua.");
      } else if (page === "register") {
        const response = await register(email, password);
        setVerificationChallenge({ challengeId: response.verificationChallengeId, email });
        setMessage(`Am trimis codul de confirmare la ${email}.`);
      } else if (loginChallenge) {
        const code = String(formData.get("code") ?? "").trim();
        const response = await verifyLogin(loginChallenge.challengeId, code);
        sessionStorage.setItem("campusCanteenAccessToken", response.accessToken);
        setAccessToken(response.accessToken);
        setSession({ accessToken: response.accessToken, email });
        setLoginChallenge(null);
        changePage("menu");
      } else {
        const response = await login(email, password);
        setLoginChallenge({ challengeId: response.challengeId, email });
        setMessage(`Am trimis un cod de autentificare la ${email}.`);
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

  if (page === "history") {
    return (
      <OrderHistoryPage
        accessToken={accessToken}
        onBackToMenu={() => changePage("menu")}
        onOpenAccount={() => changePage("login")}
        onOpenProfile={() => changePage("profile")}
        onReorder={handleReorder}
      />
    );
  }
  if (page === "profile") {
    return (
      <ProfilePage
        session={session}
        onBackToMenu={() => changePage("menu")}
        onOpenAccount={() => changePage("login")}
        onOpenHistory={() => changePage("history")}
      />
    );
  }
  if (page === "kitchen") {
    return isKitchenStaff
      ? <KitchenPage accessToken={accessToken} onBackToMenu={() => changePage("menu")} />
      : <main className="auth-page"><section className="forecast-message"><strong>Acces rezervat personalului bucătăriei.</strong><p>Autentifică-te cu un cont KitchenStaff.</p><button className="account-button" onClick={() => changePage("menu")} type="button">Înapoi la meniu</button></section></main>;
  }
  if (page === "forecast") {
    return isKitchenStaff
      ? <ForecastPage accessToken={accessToken} onBackToMenu={() => changePage("menu")} />
      : <main className="auth-page"><section className="forecast-message"><strong>Acces rezervat personalului bucătăriei.</strong><p>Autentifică-te cu un cont KitchenStaff.</p><button className="account-button" onClick={() => changePage("menu")} type="button">Înapoi la meniu</button></section></main>;
  }
  if (page === "daily-report") {
    return isKitchenStaff
      ? <DailyReportPage accessToken={accessToken} onBackToMenu={() => changePage("menu")} />
      : <main className="auth-page"><section className="forecast-message"><strong>Acces rezervat personalului bucătăriei.</strong><p>Autentifică-te cu un cont KitchenStaff.</p><button className="account-button" onClick={() => changePage("menu")} type="button">Înapoi la meniu</button></section></main>;
  }

  if (page === "menu") {
    return (
      <MenuPage
        accessToken={accessToken}
        reorderOrderId={reorderOrderId}
        onReorderHandled={clearReorder}
        onOpenAccount={() => changePage("login")}
        onOpenHistory={() => changePage("history")}
        onOpenProfile={() => changePage("profile")}
        onOpenKitchen={() => changePage("kitchen")}
        onOpenForecast={() => changePage("forecast")}
        onOpenDailyReport={() => changePage("daily-report")}
        isKitchenStaff={isKitchenStaff}
        onSessionExpired={() => {
          sessionStorage.removeItem("campusCanteenAccessToken");
          setAccessToken("");
          setSession(null);
          setMessage("Sesiunea a expirat. Autentifică-te din nou.");
          setPage("login");
        }}
        onSignOut={() => {
          sessionStorage.removeItem("campusCanteenAccessToken");
          setAccessToken("");
          setSession(null);
          changePage("menu");
        }}
      />
    );
  }

  return (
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
          <button className="account-button" onClick={() => changePage("menu")} type="button">
            Meniu
          </button>
          <button className="account-button" onClick={() => changePage("history")} type="button">
            Istoricul comenzilor
          </button>
          <button className="account-button" onClick={() => changePage("profile")} type="button">
            Profil și preferințe
          </button>
          <a aria-current="page" className="menu-nav-active" href="#account" onClick={(event) => event.preventDefault()}>
            Contul meu
          </a>
        </nav>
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
              {verificationChallenge ? "Confirmă-ți emailul" : loginChallenge ? "Verifică-ți emailul" : page === "login" ? "Bine ai revenit" : "Creează-ți cont"}
              <span>.</span>
            </h2>
            <p>
              {verificationChallenge
                ? `Introdu codul de confirmare primit la ${verificationChallenge.email}.`
                : loginChallenge
                ? `Introdu codul primit la ${loginChallenge.email}.`
                : page === "login"
                ? "Intră în contul tău de student."
                : "Folosește datele contului tău instituțional."}
            </p>
          </div>

          <form className="auth-form" onSubmit={handleSubmit}>
            {verificationChallenge || loginChallenge ? <div className="form-field">
              <label htmlFor="authCode">{verificationChallenge ? "Cod de confirmare" : "Cod de autentificare"}</label>
              <div className="input-wrap">
                <input autoComplete="one-time-code" autoFocus id="authCode" inputMode="numeric" maxLength={6} name="code" pattern="[0-9]{6}" placeholder="Introdu codul din email" required />
              </div>
              <button className="text-button" onClick={() => { setVerificationChallenge(null); setLoginChallenge(null); setMessage(""); }} type="button">Înapoi</button>
            </div> : <>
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
            </>}

            {page === "register" && (
              <>
                <p className="field-hint">
                  Parola trebuie să aibă 12–128 de caractere, cel puțin o majusculă și un caracter special.
                </p>
                <p className="otp-note">Folosește o adresă @student.uaic.ro. Vei confirma adresa cu un cod trimis pe email.</p>
              </>
            )}

            <button className="submit-button" disabled={isSubmitting} type="submit">
              <span>{isSubmitting ? "Se procesează..." : verificationChallenge ? "Confirmă emailul" : loginChallenge ? "Verifică codul" : page === "login" ? "Intră în cont" : "Creează cont"}</span>
              <span aria-hidden="true" className="button-arrow">⟶</span>
            </button>
          </form>

          <p aria-live="polite" className="form-message">{message}</p>

          <p className="switch-page">
            {page === "login" ? "Nu ai încă un cont?" : "Ai deja un cont?"}
            <button
              onClick={() => changePage(page === "login" ? "register" : "login")}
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
  );
}
