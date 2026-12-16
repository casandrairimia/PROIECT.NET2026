import type { Favorites } from "./menu/useFavorites";
import { displayDishName } from "./displayDishName";
import { useEffect, useState, type FormEvent } from "react";
import { fetchWithSession } from "./api/client";
import { readApiError } from "./api/menu";
import { ActionButton, EmptyState, FeedbackMessage, FormField, LoadingState } from "./components/Ui";
import CampusNavigation, { type CampusNavigationContext } from "./CampusNavigation";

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

export default function ProfilePage({ session, navigation, favorites }: {
    favorites: Favorites;
    session: { accessToken: string; email: string } | null;
    navigation: CampusNavigationContext;
}) {
    const [profile, setProfile] = useState({ ...initialProfile, email: session?.email ?? "" });
    const [allergensInput, setAllergensInput] = useState("");
    const [message, setMessage] = useState("");
    const [profileExists, setProfileExists] = useState<boolean | null>(null);
    const [saving, setSaving] = useState(false);
    const [loading, setLoading] = useState(Boolean(session));
    const [loadError, setLoadError] = useState(false);
    const [reloadProfile, setReloadProfile] = useState(0);

    useEffect(() => {
        if (!session) {
            setLoading(false);
            return;
        }
        const controller = new AbortController();
        setLoading(true);
        setLoadError(false);
        setProfileExists(null);
        setMessage("");

        async function loadProfile(accessToken: string) {
            try {
                const response = await fetchWithSession(profilePath, {
                    headers: { Authorization: `Bearer ${accessToken}` },
                    signal: controller.signal,
                }, accessToken);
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
                if (!controller.signal.aborted) {
                    setLoadError(true);
                    setMessage(error instanceof Error ? error.message : "Profilul nu a putut fi încărcat.");
                }
            } finally {
                if (!controller.signal.aborted) setLoading(false);
            }
        }

        void loadProfile(session.accessToken);
        return () => controller.abort();
    }, [session, reloadProfile]);

    async function handleSubmit(event: FormEvent<HTMLFormElement>) {
        event.preventDefault();
        if (!session || profileExists === null || saving) return;

        setSaving(true);
        setMessage("");
        try {
            const response = await fetchWithSession(profilePath, {
                method: profileExists ? "PUT" : "POST",
                headers: {
                    Authorization: `Bearer ${session.accessToken}`,
                    "Content-Type": "application/json",
                },
                body: JSON.stringify({
                    ...profile,
                    allergens: allergensInput.split(",").map((value) => value.trim()).filter(Boolean),
                }),
            }, session.accessToken);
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
        <main className="menu-page profile-page">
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

                <CampusNavigation activePage="profile" {...navigation} />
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

                <div className="profile-details">
                {session && (
                    <section className="favorites-panel profile-favorites" aria-labelledby="profile-favorites-title">
                        <h2 id="profile-favorites-title">Preparate favorite ({favorites.items.length})</h2>
                        {favorites.error ? (
                            <p role="alert">
                                {favorites.error} <button type="button" onClick={favorites.retry}>Reîncearcă</button>
                            </p>
                        ) : favorites.items.length === 0 && (
                            <p>{favorites.disabled ? "Se încarcă favoritele..." : "Apasă pe inima unui preparat din meniu pentru a-l salva aici."}</p>
                        )}
                        {favorites.items.map((item) => (
                            <div className="favorite-row" key={item.id}>
                                <span>{displayDishName(item.title)}</span>
                                <button
                                    type="button"
                                    className="favorite-remove"
                                    aria-label={`Elimină ${item.title} din favorite`}
                                    disabled={favorites.disabled}
                                    onClick={() => favorites.toggle(item)}
                                >×</button>
                            </div>
                        ))}
                    </section>
                )}
                {loading && <LoadingState>Se încarcă profilul...</LoadingState>}
                {!loading && !loadError && profileExists === false && (
                    <EmptyState title="Profilul tău este aproape gata.">
                        Completează datele și preferințele, apoi salvează-le.
                    </EmptyState>
                )}

                <form aria-busy={loading || saving} className="auth-card profile-card" onSubmit={handleSubmit}>
                    <div className="card-accent" />
                    <fieldset className="profile-controls" disabled={loading || saving}>

                    <FormField id="profile-name" label="Nume complet">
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
                    </FormField>

                    <FormField id="profile-email" label="Email instituțional" hint="Emailul este asociat contului de student.">
                        <div className="input-wrap">
                            <input
                                autoComplete="email"
                                id="profile-email"
                                readOnly
                                type="email"
                                value={profile.email}
                            />
                        </div>
                    </FormField>

                    <FormField id="profile-phone" label="Număr de telefon">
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
                    </FormField>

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

                    <FormField id="profile-allergens" label="Alergeni personali" hint="Separă alergenii prin virgulă și folosește denumirile afișate în meniu." hintId="allergens-hint">
                        <div className="input-wrap">
                            <input
                                aria-describedby="allergens-hint"
                                id="profile-allergens"
                                onChange={(event) => setAllergensInput(event.target.value)}
                                placeholder="lapte, ouă, arahide"
                                value={allergensInput}
                            />
                        </div>
                    </FormField>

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
                            Vreau notificări despre comenzi în aplicație și prin email, plus emailuri când favoritele mele apar în meniul zilei
                        </label>
                    </fieldset>

                    <ActionButton appearance="primary" className="submit-button profile-save-button" disabled={!session || profileExists === null || saving || loading} type="submit">
                        <span>{saving ? "Se salvează..." : "Salvează modificările"}</span>
                        <span aria-hidden="true" className="button-arrow">⟶</span>
                    </ActionButton>
                    </fieldset>

                    <FeedbackMessage className="form-message" kind={message === "Profilul a fost salvat." ? "success" : "error"}>
                        {session ? message : "Autentifică-te pentru a salva profilul."}
                    </FeedbackMessage>
                    {loadError && session && (
                        <ActionButton appearance="secondary" onClick={() => setReloadProfile((value) => value + 1)} type="button">
                            Încearcă din nou
                        </ActionButton>
                    )}
                </form>
                </div>
            </section>
        </main>
    );
}
