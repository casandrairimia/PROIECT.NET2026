import { useEffect, useState } from "react";

interface OrderLine {
    dailyMenuEntryId: string;
    quantity: number;
    unitPrice: number;
    menuItemName?: string;
}

interface ApiOrder {
    orderId: string;
    menuDate: string;
    status: string;
    totalPrice: number;
    lines: OrderLine[];
}

interface OrdersResponse {
    orders: ApiOrder[];
}

interface OrderHistoryPageProps {
    accessToken?: string;
    focusOrderId?: string | null;
    onBackToMenu: () => void;
    onOpenAccount: () => void;
    onOpenNotifications: () => void;
    onOpenProfile: () => void;
    onReorder: (orderId: string) => void;
}

const statusLabels: Record<string, string> = {
    Placed: "În pregătire",
    Cancelled: "Anulată",
    PickedUp: "Ridicată",
    NoShow: "Neprezentare",
};

function formatDate(value: string) {
    return new Intl.DateTimeFormat("ro-RO", {
        day: "numeric",
        month: "long",
        year: "numeric",
    }).format(new Date(`${value}T12:00:00`));
}

function formatPrice(value: number) {
    return new Intl.NumberFormat("ro-RO", {
        style: "currency",
        currency: "RON",
    }).format(value);
}

export default function OrderHistoryPage({
    accessToken,
    focusOrderId,
    onBackToMenu,
    onOpenAccount,
    onOpenNotifications,
    onOpenProfile,
    onReorder,
}: OrderHistoryPageProps) {
    const [orders, setOrders] = useState<ApiOrder[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");

    useEffect(() => {
        const controller = new AbortController();

        async function loadOrders() {
            if (!accessToken) {
                setError("Autentifică-te pentru a vedea istoricul comenzilor.");
                setLoading(false);
                return;
            }

            try {
                const response = await fetch(
                    "/api/v1/orders/mine?page=1&pageSize=10",
                    {
                        headers: {
                            Authorization: `Bearer ${accessToken}`,
                        },
                        signal: controller.signal,
                    },
                );

                if (!response.ok) {
                    if (response.status === 401) {
                        throw new Error("Sesiunea a expirat. Autentifică-te din nou.");
                    }

                    throw new Error("Nu s-a putut încărca istoricul comenzilor.");
                }

                const data = (await response.json()) as OrdersResponse;
                let loadedOrders = data.orders ?? [];
                if (focusOrderId && !loadedOrders.some((order) => order.orderId === focusOrderId)) {
                    const focusedResponse = await fetch(`/api/v1/orders/${focusOrderId}`, {
                        headers: { Authorization: `Bearer ${accessToken}` },
                        signal: controller.signal,
                    });
                    if (focusedResponse.ok) {
                        loadedOrders = [...loadedOrders, await focusedResponse.json() as ApiOrder];
                    }
                }
                setOrders(loadedOrders);
            } catch (requestError) {
                if (
                    !controller.signal.aborted &&
                    requestError instanceof Error
                ) {
                    setError(requestError.message);
                }
            } finally {
                if (!controller.signal.aborted) {
                    setLoading(false);
                }
            }
        }

        void loadOrders();

        return () => controller.abort();
    }, [accessToken, focusOrderId]);

    useEffect(() => {
        if (!loading && focusOrderId) {
            document.getElementById(`order-${focusOrderId}`)?.scrollIntoView({
                behavior: "smooth",
                block: "center",
            });
        }
    }, [focusOrderId, loading, orders]);

    return (
        <main className="menu-page">
            <header className="menu-header">
                <a
                    aria-label="Cantina Campus"
                    className="brand"
                    href="#istoric"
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

                    <a aria-current="page" className="menu-nav-active" href="#istoric">
                        Istoricul comenzilor
                    </a>

                    <button className="account-button" onClick={onOpenNotifications} type="button">
                        Notificări
                    </button>

                    <button className="account-button" onClick={onOpenProfile} type="button">
                        Profil și preferințe
                    </button>

                    <button className="account-button" onClick={onOpenAccount} type="button">
                        Contul meu
                    </button>
                </nav>
            </header>

            <section
                aria-labelledby="history-title"
                className="history-content"
                id="istoric"
            >
                <div className="history-heading">
                    <p className="menu-eyebrow">Contul meu</p>
                    <h1 id="history-title">Istoricul comenzilor</h1>
                    <p>
                        Vezi comenzile tale recente și poți pregăti rapid o comandă nouă.
                    </p>
                </div>

                <div aria-label="Comenzile mele" className="history-list" aria-busy={loading}>
                    {loading && <p role="status">Se încarcă comenzile...</p>}

                    {!loading && error && <p role="alert">{error}</p>}

                    {!loading && !error && orders.length === 0 && (
                        <p>Nu ai încă nicio comandă.</p>
                    )}

                    {!loading && !error && orders.map((order) => {
                        const statusLabel = statusLabels[order.status] ?? order.status;
                        const statusClass = statusLabel
                            .toLowerCase()
                            .replaceAll(" ", "-");

                        return (
                            <article className="history-card" id={`order-${order.orderId}`} key={order.orderId}>
                                <div className="history-card-heading">
                                    <div>
                                        <p className="history-order-id">
                                            Comanda {order.orderId.slice(0, 8).toUpperCase()}
                                        </p>
                                        <p className="history-date">{formatDate(order.menuDate)}</p>
                                    </div>

                                    <span className={`history-status history-status-${statusClass}`}>
                                        {statusLabel}
                                    </span>
                                </div>

                                <ul className="history-items">
                                    {order.lines.map((line) => (
                                        <li key={line.dailyMenuEntryId}>
                                            {line.menuItemName ?? `Preparat ${line.dailyMenuEntryId}`}
                                            {` × ${line.quantity}`}
                                        </li>
                                    ))}
                                </ul>

                                <div className="history-card-footer">
                                    <strong>{formatPrice(order.totalPrice)}</strong>
                                    <button
                                        className="reorder-button"
                                        onClick={() => {
                                            setMessage("");
                                            onReorder(order.orderId);
                                        }}
                                        type="button"
                                    >
                                        Comandă din nou
                                    </button>
                                </div>
                            </article>
                        );
                    })}
                </div>

                <p aria-live="polite" className="history-message">
                    {message}
                </p>
            </section>
        </main>
    );
}
