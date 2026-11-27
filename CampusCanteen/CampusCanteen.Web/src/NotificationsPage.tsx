import { useEffect, useState } from "react";
import { ApiError } from "./api/client";
import {
  getStudentNotifications,
  markStudentNotificationRead,
  type StudentNotificationsResponse,
} from "./api/notifications";

interface NotificationsPageProps {
  accessToken: string;
  onBackToMenu: () => void;
  onOpenAccount: () => void;
  onOpenHistory: () => void;
  onOpenOrder: (orderId: string) => void;
  onOpenProfile: () => void;
  onSessionExpired: () => void;
}

function formatDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(new Date(value));
}

function getErrorMessage(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  if (error instanceof TypeError) {
    return "Nu s-a putut contacta API-ul. Verifică dacă serverul rulează.";
  }
  return error instanceof Error ? error.message : "Notificările nu au putut fi încărcate.";
}

export default function NotificationsPage({
  accessToken,
  onBackToMenu,
  onOpenAccount,
  onOpenHistory,
  onOpenOrder,
  onOpenProfile,
  onSessionExpired,
}: NotificationsPageProps) {
  const [result, setResult] = useState<StudentNotificationsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [markingId, setMarkingId] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();

    async function loadNotifications() {
      if (!accessToken) {
        setError("Autentifică-te pentru a vedea notificările.");
        setLoading(false);
        return;
      }

      setLoading(true);
      setError("");
      try {
        const notifications = await getStudentNotifications(accessToken);
        if (!controller.signal.aborted) setResult(notifications);
      } catch (requestError) {
        if (!controller.signal.aborted) {
          if (requestError instanceof ApiError && requestError.status === 401) {
            onSessionExpired();
          } else {
            setError(getErrorMessage(requestError));
          }
        }
      } finally {
        if (!controller.signal.aborted) setLoading(false);
      }
    }

    void loadNotifications();
    return () => controller.abort();
  }, [accessToken, onSessionExpired]);

  async function markAsRead(notificationId: string) {
    if (!accessToken || !result) return;
    const notification = result.items.find((item) => item.id === notificationId);
    if (!notification || notification.readAt) return;

    setMarkingId(notificationId);
    setError("");
    try {
      await markStudentNotificationRead(accessToken, notificationId);
      setResult((current) => current && ({
        ...current,
        unreadCount: Math.max(0, current.unreadCount - 1),
        items: current.items.map((item) => item.id === notificationId
          ? { ...item, readAt: new Date().toISOString() }
          : item),
      }));
    } catch (requestError) {
      if (requestError instanceof ApiError && requestError.status === 401) {
        onSessionExpired();
      } else {
        setError(getErrorMessage(requestError));
      }
    } finally {
      setMarkingId(null);
    }
  }

  const unreadCount = result?.unreadCount ?? 0;

  return (
    <main className="menu-page">
      <header className="menu-header">
        <a aria-label="Cantina Campus" className="brand" href="#notificari" onClick={(event) => event.preventDefault()}>
          <span aria-hidden="true" className="brand-mark">
            <svg fill="none" viewBox="0 0 24 24">
              <path d="M7 3v7m4-7v7M7 7h4m-2 0v14M17 3v18m0-18c-2 2-3 5-3 8h3" />
            </svg>
          </span>
          <span>Cantina Campus</span>
        </a>
        <nav aria-label="Navigare principală" className="menu-nav">
          <button className="account-button" onClick={onBackToMenu} type="button">Meniu</button>
          <button className="account-button" onClick={onOpenHistory} type="button">Istoricul comenzilor</button>
          <a aria-current="page" className="menu-nav-active" href="#notificari">
            Notificări{unreadCount > 0 ? ` (${unreadCount})` : ""}
          </a>
          <button className="account-button" onClick={onOpenProfile} type="button">Profil și preferințe</button>
        </nav>
      </header>

      <section aria-labelledby="notifications-title" className="history-content" id="notificari">
        <div className="history-heading">
          <p className="menu-eyebrow">Contul meu</p>
          <h1 id="notifications-title">Notificări<span>.</span></h1>
          <p aria-live="polite">Ai {unreadCount} notificări necitite.</p>
        </div>

        <div aria-label="Lista notificărilor" aria-busy={loading} className="history-list">
          {loading && <p role="status">Se încarcă notificările...</p>}
          {!loading && error && (
            <div role="alert">
              <p>{error}</p>
              {!accessToken && (
                <button className="reorder-button" onClick={onOpenAccount} type="button">
                  Intră în cont
                </button>
              )}
            </div>
          )}
          {!loading && !error && result?.items.length === 0 && (
            <p>Nu ai notificări momentan.</p>
          )}
          {!loading && !error && result?.items.map((notification) => (
            <article className="history-card" key={notification.id}>
              <div className="history-card-heading">
                <div>
                  <p className="history-order-id">Comanda {notification.orderId.slice(0, 8).toUpperCase()}</p>
                  <p className="history-date">{formatDate(notification.createdAt)}</p>
                </div>
                {!notification.readAt && (
                  <span className="history-status history-status-în-pregătire">Necitită</span>
                )}
              </div>
              <p>{notification.message}</p>
              <div className="history-card-footer">
                <button className="reorder-button" onClick={() => onOpenOrder(notification.orderId)} type="button">
                  Deschide comanda
                </button>
                {!notification.readAt && (
                  <button
                    className="secondary-button"
                    disabled={markingId === notification.id}
                    onClick={() => void markAsRead(notification.id)}
                    type="button"
                  >
                    {markingId === notification.id ? "Se salvează..." : "Marchează ca citită"}
                  </button>
                )}
              </div>
            </article>
          ))}
        </div>
      </section>
    </main>
  );
}
