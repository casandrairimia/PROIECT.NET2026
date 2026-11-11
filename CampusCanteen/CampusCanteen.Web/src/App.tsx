import { useCallback, useState, type FormEvent } from "react";
import MenuPage from "./MenuPage";
import OrderHistoryPage from "./OrderHistoryPage";
import ProfilePage from "./ProfilePage";
import { readApiError } from "./api/menu";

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

  const [session, setSession] = useState<{ accessToken: string; email: string } | null>(null);
  const [reorderOrderId, setReorderOrderId] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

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

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);

    if (
      page === "register" &&
      formData.get("password") !== formData.get("confirmPassword")
    ) {
      setMessage("Parolele nu coincid. Verifică-le și încearcă din nou.");
      return;
    }

    const email = String(formData.get("email") ?? "").trim();
    setSubmitting(true);
    setMessage("");
    try {
      const response = await fetch(`/api/v1/auth/${page}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email, password: formData.get("password") }),
      });
      if (response.status === 401) throw new Error("Emailul sau parola este incorectă.");
      if (!response.ok) throw await readApiError(response);

      if (page === "register") {
        changePage("login");
        setMessage("Contul a fost creat. Te poți autentifica.");
      } else {
        const { accessToken } = await response.json() as { accessToken: string };
        setSession({ accessToken, email });
        changePage("menu");
      }
    } catch (error) {
      setMessage(error instanceof Error ? error.message : "Cererea a eșuat.");
    } finally {
      setSubmitting(false);
    }
  }
  if (page === "history") {
    return (
        <OrderHistoryPage
            accessToken={session?.accessToken}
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

  if (page === "menu") {
    return (
        <MenuPage
            accessToken={session?.accessToken}
            reorderOrderId={reorderOrderId}
            onReorderHandled={clearReorder}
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
              <p className="field-hint">
                Parola trebuie să aibă 12–128 de caractere, cel puțin o majusculă și un caracter special.
              </p>
            )}

            <button className="submit-button" disabled={submitting} type="submit">
              <span>{page === "login" ? "Intră în cont" : "Creează cont"}</span>
              <span aria-hidden="true" className="button-arrow">⟶</span>
            </button>
          </form>

          <p aria-live="polite" className="form-message">
            {message}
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
