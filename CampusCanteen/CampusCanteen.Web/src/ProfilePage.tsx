import { useState, type FormEvent } from "react";

interface Profile {
    fullName: string;
    email: string;
    phone: string;
    vegetarian: boolean;
    glutenFree: boolean;
    lactoseFree: boolean;
    orderNotifications: boolean;
}

const initialProfile: Profile = {
    fullName: "",
    email: "student@example.edu",
    phone: "",
    vegetarian: false,
    glutenFree: false,
    lactoseFree: false,
    orderNotifications: true,
};

export default function ProfilePage({onBackToMenu, onOpenAccount, onOpenHistory, }: {
    onBackToMenu: () => void;
    onOpenAccount: () => void;
    onOpenHistory: () => void;
}) {
    const [profile, setProfile] = useState(initialProfile);
    const [message, setMessage] = useState("");

    function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        setMessage("Preferințele au fost salvate local. Conectarea la cont va fi disponibilă după integrarea backendului.");
    }

    function updatePreference(
        preference: "vegetarian" | "glutenFree" | "lactoseFree" | "orderNotifications",
        checked: boolean,
    ) {
        setProfile((current) => ({ ...current, [preference]: checked }));
        setMessage("");
    }

    return (
        <main className="menu-page">
            <header className="menu-header">
                <a
                    aria-label="Cantina Campus"
                    className="brand"
                    href="#profil"
                    onClick={(event) => event.preventDefault()}
                >
          <span aria-hidden="true" className="brand-mark">
            <svg fill="none" viewBox="0 0 24 24">
              <path d="M7 3v7m4-7v7M7 7h4m-2 0v14M17 3v18m0-18c-2 2-3 5-3 8h3" />
            </svg>
          </span>
                    <span>Cantina Campus</span>
                </a>

                <nav aria-label="Navigare principală" className="menu-nav">
                    <button className="account-button" onClick={onBackToMenu} type="button">
                        Meniu
                    </button>

                    <button className="account-button" onClick={onOpenAccount} type="button">
                        Contul meu
                    </button>

                    <a aria-current="page" className="menu-nav-active" href="#profil">
                        Profil și preferințe
                    </a>

                    <button className="account-button" onClick={onOpenHistory} type="button">
                        Istoricul comenzilor
                    </button>
                </nav>
            </header>

            <section
                aria-labelledby="profile-title"
                className="history-content"
                id="profil"
            >
                <div className="history-heading">
                    <p className="menu-eyebrow">Contul meu</p>
                    <h1 id="profile-title">Profil și preferințe</h1>
                    <p>Actualizează datele și preferințele folosite pentru comenzile tale.</p>
                </div>

                <form className="auth-card profile-card" onSubmit={handleSubmit}>
                    <div className="card-accent" />

                    <div className="form-field">
                        <label htmlFor="profile-name">Nume complet</label>
                        <div className="input-wrap">
                            <input
                                autoComplete="name"
                                id="profile-name"
                                onChange={(event) => {
                                    setProfile((current) => ({
                                        ...current,
                                        fullName: event.target.value,
                                    }));
                                    setMessage("");
                                }}
                                required
                                value={profile.fullName}
                            />
                        </div>
                    </div>

                    <div className="form-field">
                        <label htmlFor="profile-email">Email instituțional</label>
                        <div className="input-wrap">
                            <input
                                autoComplete="email"
                                id="profile-email"
                                readOnly
                                type="email"
                                value={profile.email}
                            />
                        </div>
                        <p className="field-hint">Emailul este asociat contului de student.</p>
                    </div>

                    <div className="form-field">
                        <label htmlFor="profile-phone">Număr de telefon</label>
                        <div className="input-wrap">
                            <input
                                autoComplete="tel"
                                id="profile-phone"
                                onChange={(event) => {
                                    setProfile((current) => ({
                                        ...current,
                                        phone: event.target.value,
                                    }));
                                    setMessage("");
                                }}
                                placeholder="07xx xxx xxx"
                                type="tel"
                                value={profile.phone}
                            />
                        </div>
                    </div>

                    <fieldset className="profile-preferences">
                        <legend>Preferințe alimentare</legend>

                        <label>
                            <input
                                checked={profile.vegetarian}
                                onChange={(event) =>
                                    updatePreference("vegetarian", event.target.checked)
                                }
                                type="checkbox"
                            />
                            Prefer preparate vegetariene
                        </label>

                        <label>
                            <input
                                checked={profile.glutenFree}
                                onChange={(event) =>
                                    updatePreference("glutenFree", event.target.checked)
                                }
                                type="checkbox"
                            />
                            Prefer preparate fără gluten
                        </label>

                        <label>
                            <input
                                checked={profile.lactoseFree}
                                onChange={(event) =>
                                    updatePreference("lactoseFree", event.target.checked)
                                }
                                type="checkbox"
                            />
                            Prefer preparate fără lactoză
                        </label>
                    </fieldset>

                    <fieldset className="profile-preferences">
                        <legend>Notificări</legend>
                        <label>
                            <input
                                checked={profile.orderNotifications}
                                onChange={(event) =>
                                    updatePreference("orderNotifications", event.target.checked)
                                }
                                type="checkbox"
                            />
                            Vreau notificări despre comenzile mele
                        </label>
                    </fieldset>

                    <button className="submit-button profile-save-button" type="submit">
                        <span>Salvează modificările</span>
                        <span aria-hidden="true" className="button-arrow">⟶</span>
                    </button>

                    <p aria-live="polite" className="form-message">
                        {message}
                    </p>
                </form>
            </section>
        </main>
    );
}