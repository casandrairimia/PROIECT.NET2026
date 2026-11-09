import { useState, type FormEvent } from "react";
import MenuPage from "./MenuPage";
import OrderHistoryPage from "./OrderHistoryPage";
import ProfilePage from "./ProfilePage";

type AppPage = "menu" | "login" | "register" | "history" | "profile";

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

  function changePage(nextPage: AppPage) {
    setPage(nextPage);
    setPasswordVisible(false);
    setMessage("");
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);

    if (
      page === "register" &&
      formData.get("password") !== formData.get("confirmPassword")
    ) {
      setMessage("Parolele nu coincid. Verifică-le și încearcă din nou.");
      return;
    }

    setMessage(
      page === "register"
        ? "Crearea contului și trimiterea codului OTP vor fi disponibile după conectarea backendului."
        : "Autentificarea va fi disponibilă după conectarea backendului.",
    );
  }
  if (page === "history") {
    return (
        <OrderHistoryPage
            onBackToMenu={() => changePage("menu")}
            onOpenAccount={() => changePage("login")}
            onOpenProfile={() => changePage("profile")}
        />
    );
  }
  if (page === "profile") {
    return (
        <ProfilePage
            onBackToMenu={() => changePage("menu")}
            onOpenAccount={() => changePage("login")}
            onOpenHistory={() => changePage("history")}
        />
    );
  }

  if (page === "menu") {
    return (
        <MenuPage
            onOpenAccount={() => changePage("login")}
            onOpenHistory={() => changePage("history")}
            onOpenProfile={() => changePage("profile")}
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
        <button
          className="auth-menu-link"
          onClick={() => changePage("menu")}
          type="button"
        >
          Meniu
        </button>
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
              {page === "login" ? "Bine ai revenit" : "Creează-ți cont"}
              <span>.</span>
            </h2>
            <p>
              {page === "login"
                ? "Intră în contul tău de student."
                : "Folosește datele contului tău instituțional."}
            </p>
          </div>

          <form className="auth-form" onSubmit={handleSubmit}>
            {page === "register" && (
              <div className="form-field">
                <label htmlFor="fullName">Nume complet</label>
                <input
                  autoComplete="name"
                  id="fullName"
                  name="fullName"
                  placeholder="Numele și prenumele"
                  required
                />
              </div>
            )}

            <div className="form-field">
              <label htmlFor="email">Email instituțional</label>
              <div className="input-wrap">
                <MailIcon />
                <input
                  autoComplete="email"
                  id="email"
                  name="email"
                  placeholder="nume@universitate.ro"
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

            {page === "register" && (
              <p className="otp-note">
                Vom trimite un cod OTP la emailul instituțional pentru
                verificare. Trimiterea se activează după integrarea backendului.
              </p>
            )}

            <button className="submit-button" type="submit">
              <span>{page === "login" ? "Intră în cont" : "Creează cont"}</span>
              <span aria-hidden="true" className="button-arrow">⟶</span>
            </button>
          </form>

          <p aria-live="polite" className="form-message">
            {message ||
              (page === "register"
                ? "Trimiterea codului OTP va fi activată odată cu backendul."
                : "")}
          </p>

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
