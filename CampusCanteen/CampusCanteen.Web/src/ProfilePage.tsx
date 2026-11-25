import { useEffect, useState, type FormEvent } from "react";
import { readApiError } from "./api/menu";

const profilePath = "/api/v1/student/profile";

interface Profile {
    fullName: string;
    email: string;
    phone: string | null;
    allergens: string[];
    vegetarian: boolean;
    glutenFree: boolean;
    lactoseFree: boolean;
    orderNotifications: boolean;
}

const initialProfile: Profile = {
    fullName: "",
    email: "",
    allergens: [],
    phone: "",
    vegetarian: false,
    glutenFree: false,
    lactoseFree: false,
    orderNotifications: true,
};

export default function ProfilePage({ session, onBackToMenu, onOpenAccount, onOpenHistory, onOpenNotifications }: {
    session: { accessToken: string; email: string } | null;
    onBackToMenu: () => void;
    onOpenAccount: () => void;
    onOpenHistory: () => void;
    onOpenNotifications: () => void;
}) {
    const [profile, setProfile] = useState({ ...initialProfile, email: session?.email ?? "" });
    const [allergensInput, setAllergensInput] = useState("");
    const [message, setMessage] = useState("");
    const [profileExists, setProfileExists] = useState<boolean | null>(null);
    const [saving, setSaving] = useState(false);

    useEffect(() => {
        if (!session) return;
        const controller = new AbortController();

        async function loadProfile(accessToken: string) {
            try {
                const response = await fetch(profilePath, {
                    headers: { Authorization: `Bearer ${accessToken}` },
                    signal: controller.signal,
                });
                if (response.status === 404) {
                    setProfileExists(false);
                    return;
                }
                if (!response.ok) throw await readApiError(response);

                const saved = await response.json() as Profile;
                setProfile(saved);
                setAllergensInput(saved.allergens.join(", "));
                setProfileExists(true);
            } catch (error) {
                if (!controller.signal.aborted)
                    setMessage(error instanceof Error ? error.message : "Profilul nu a putut fi încărcat.");
            }
        }

        void loadProfile(session.accessToken);
        return () => controller.abort();
    }, [session]);

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!session || profileExists === null || saving) return;

        setSaving(true);
        setMessage("");
        try {
            const response = await fetch(profilePath, {
                method: profileExists ? "PUT" : "POST",
                headers: {
                    Authorization: `Bearer ${session.accessToken}`,
                    "Content-Type": "application/json",
                },
                body: JSON.stringify({
                    ...profile,
                    allergens: allergensInput.split(",").map((value) => value.trim()).filter(Boolean),
                }),
            });
            if (!response.ok) throw await readApiError(response);

            const saved = await response.json() as Profile;
            setProfile(saved);
            setAllergensInput(saved.allergens.join(", "));
            setProfileExists(true);
            setMessage("Profilul a fost salvat.");
        } catch (error) {
            setMessage(error instanceof Error ? error.message : "Profilul nu a putut fi salvat.");
        } finally {
            setSaving(false);
        }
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

                    <button className="account-button" onClick={onOpenHistory} type="button">
                        Istoricul comenzilor
                    </button>

                    <button className="account-button" onClick={onOpenNotifications} type="button">
                        Notificări
                    </button>

                    <a aria-current="page" className="menu-nav-active" href="#profil">
                        Profil și preferințe
                    </a>

                    <button className="account-button" onClick={onOpenAccount} type="button">
                        Contul meu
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
                                    const phone = event.target.value.replace(/\D/g, "").slice(0, 10);
                                    setProfile((current) => ({
                                        ...current,
                                        phone,
                                    }));
                                    setMessage("");
                                }}
                                inputMode="numeric"
                                maxLength={10}
                                placeholder="07xx xxx xxx"
                                pattern="[0-9]{10}"
                                title="Introdu exact 10 cifre."
                                type="tel"
                                value={profile.phone ?? ""}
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

                    <div className="form-field">
                        <label htmlFor="profile-allergens">Alergeni personali</label>
                        <div className="input-wrap">
                            <input
                                aria-describedby="allergens-hint"
                                id="profile-allergens"
                                onChange={(event) => setAllergensInput(event.target.value)}
                                placeholder="lapte, ouă, arahide"
                                value={allergensInput}
                            />
                        </div>
                        <p className="field-hint" id="allergens-hint">
                            Separă alergenii prin virgulă și folosește denumirile afișate în meniu.
                        </p>
                    </div>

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

                    <button className="submit-button profile-save-button" disabled={!session || profileExists === null || saving} type="submit">
                        <span>Salvează modificările</span>
                        <span aria-hidden="true" className="button-arrow">⟶</span>
                    </button>

                    <p aria-live="polite" className="form-message">
                        {session ? message : "Autentifică-te pentru a salva profilul."}
                    </p>
                </form>
            </section>
        </main>
    );
}
