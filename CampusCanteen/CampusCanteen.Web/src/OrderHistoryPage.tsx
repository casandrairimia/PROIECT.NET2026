import { displayDishName } from "./displayDishName";
import { useEffect, useState } from "react";
import { fetchWithSession } from "./api/client";
import { getMyReviews, type MyReview } from "./api/reviews";
import CampusNavigation, { type CampusNavigationContext } from "./CampusNavigation";
import { ActionButton, DisclosurePanel, EmptyState, FeedbackMessage, LoadingState } from "./components/Ui";
import { ReviewForm } from "./reviews/ReviewForm";

interface OrderLine {
    dailyMenuEntryId: string;
    quantity: number;
    unitPrice: number;
    menuItemName?: string | null;
    menuItemId?: string | null;
}

interface ApiOrder {
    orderId: string;
    menuDate: string;
    status: string;
    totalPrice: number;
    lines: OrderLine[];
    pickupCode?: string | null;
    pickupStartsAt: string;
    pickupEndsAt: string;
}

interface OrdersResponse {
    orders: ApiOrder[];
}

interface OrderHistoryPageProps {
    accessToken?: string;
    focusOrderId?: string | null;
    navigation: CampusNavigationContext;
    onReorder: (orderId: string) => void;
}

const statusLabels: Record<string, string> = {
    Placed: "În pregătire",
    Cancelled: "Anulată",
    PickedUp: "Ridicată",
    Ready: "Gata de ridicare",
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
    navigation,
    onReorder,
}: OrderHistoryPageProps) {
    const [orders, setOrders] = useState<ApiOrder[]>([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");
    const [retryCount, setRetryCount] = useState(0);
    // null until loaded, so the form never appears for a dish that was already reviewed.
    const [myReviews, setMyReviews] = useState<MyReview[] | null>(null);
    const [reviewsFailed, setReviewsFailed] = useState(false);
    const [reviewsReload, setReviewsReload] = useState(0);

    useEffect(() => {
        const controller = new AbortController();
        setLoading(true);
        setError("");

        async function loadOrders() {
            if (!accessToken) {
                setError("Autentifică-te pentru a vedea istoricul comenzilor.");
                setLoading(false);
                return;
            }

            try {
                const response = await fetchWithSession(
                    "/api/v1/orders/mine?page=1&pageSize=10",
                    {
                        headers: {
                            Authorization: `Bearer ${accessToken}`,
                        },
                        signal: controller.signal,
                    },
                    accessToken,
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
                    const focusedResponse = await fetchWithSession(`/api/v1/orders/${focusOrderId}`, {
                        headers: { Authorization: `Bearer ${accessToken}` },
                        signal: controller.signal,
                    }, accessToken);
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
    }, [accessToken, focusOrderId, retryCount]);

    useEffect(() => {
        const codeWillBecomeAvailable = orders.some((order) =>
            (order.status === "Placed" || order.status === "Ready") &&
            !order.pickupCode && Date.now() < new Date(order.pickupStartsAt).getTime() &&
            Date.now() < new Date(order.pickupEndsAt).getTime());
        if (!codeWillBecomeAvailable) return;
        const timer = window.setInterval(() => setRetryCount((count) => count + 1), 15_000);
        return () => window.clearInterval(timer);
    }, [orders]);

    useEffect(() => {
        if (!accessToken) return;
        const controller = new AbortController();
        setReviewsFailed(false);

        getMyReviews(accessToken, controller.signal)
            .then((reviews) => {
                if (!controller.signal.aborted) setMyReviews(reviews);
            })
            .catch(() => {
                if (!controller.signal.aborted) setReviewsFailed(true);
            });

        return () => controller.abort();
    }, [accessToken, reviewsReload]);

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

                <CampusNavigation activePage="history" {...navigation} />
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
                    {loading && <LoadingState>Se încarcă comenzile...</LoadingState>}

                    {!loading && error && (
                        <div>
                            <FeedbackMessage kind="error">{error}</FeedbackMessage>
                            {accessToken && (
                                <ActionButton appearance="secondary" onClick={() => setRetryCount((count) => count + 1)} type="button">
                                    Încearcă din nou
                                </ActionButton>
                            )}
                        </div>
                    )}

                    {!loading && !error && orders.length === 0 && (
                        <EmptyState title="Nu ai încă nicio comandă.">
                            Comenzile plasate vor apărea aici.
                        </EmptyState>
                    )}

                    {!loading && !error && reviewsFailed
                        && orders.some((order) => order.status === "PickedUp") && (
                        <div>
                            <FeedbackMessage kind="error">
                                Review-urile tale nu au putut fi încărcate.
                            </FeedbackMessage>
                            <ActionButton
                                appearance="secondary"
                                onClick={() => setReviewsReload((count) => count + 1)}
                                type="button"
                            >
                                Reîncarcă review-urile
                            </ActionButton>
                        </div>
                    )}

                    {!loading && !error && orders.map((order) => {
                        const statusLabel = statusLabels[order.status] ?? order.status;
                        const statusClass = statusLabel
                            .toLowerCase()
                            .replaceAll(" ", "-");

                        return (
                            <DisclosurePanel
                                className="history-card"
                                defaultOpen
                                id={`order-${order.orderId}`}
                                key={order.orderId}
                                summary={(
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
                                )}
                            >
                                <ul className="history-items">
                                    {order.lines.map((line) => (
                                        <li key={line.dailyMenuEntryId}>
                                            {displayDishName(line.menuItemName ?? "Preparat indisponibil")}
                                            {` × ${line.quantity}`}
                                            {accessToken && myReviews && line.menuItemId && order.status === "PickedUp" && (
                                                <ReviewForm
                                                    accessToken={accessToken}
                                                    dishName={displayDishName(line.menuItemName ?? "preparat")}
                                                    menuItemId={line.menuItemId}
                                                    onConflict={() => setReviewsReload((count) => count + 1)}
                                                    onCreated={(review) =>
                                                        setMyReviews((current) => [...(current ?? []), review])}
                                                    review={myReviews.find(
                                                        (review) => review.menuItemId === line.menuItemId)}
                                                />
                                            )}
                                        </li>
                                    ))}
                                </ul>

                                <div className="history-card-footer">
                                    <strong>{formatPrice(order.totalPrice)}</strong>
                                    <ActionButton appearance="secondary"
                                        className="reorder-button"
                                        onClick={() => {
                                            setMessage("");
                                            onReorder(order.orderId);
                                        }}
                                        type="button"
                                    >
                                        Comandă din nou
                                    </ActionButton>
                                </div>
                                {order.pickupCode && Date.now() >= new Date(order.pickupStartsAt).getTime() && Date.now() < new Date(order.pickupEndsAt).getTime() &&
                                    (order.status === "Placed" || order.status === "Ready") && (
                                    <p className="history-pickup-code">Cod de ridicare: <strong>{order.pickupCode}</strong></p>
                                )}
                            </DisclosurePanel>
                        );
                    })}
                </div>

                <FeedbackMessage className="history-message" kind="info">
                    {message}
                </FeedbackMessage>
            </section>
        </main>
    );
}
