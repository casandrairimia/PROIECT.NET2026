import { useState } from "react";

interface Order {
    id: string;
    date: string;
    status: "Ridicată" | "Anulată" | "În pregătire";
    total: number;
    items: string[];
}

const sampleOrders: Order[] = [
    {
        id: "ORD-1048",
        date: "2026-11-08",
        status: "Ridicată",
        total: 32.5,
        items: ["Supă cremă de legume × 1", "Paste cu sos roșu × 1"],
    },
    {
        id: "ORD-1032",
        date: "2026-11-06",
        status: "Anulată",
        total: 18,
        items: ["Salată cu brânză × 1"],
    },
    {
        id: "ORD-1017",
        date: "2026-11-04",
        status: "În pregătire",
        total: 25,
        items: ["Paste cu sos roșu × 1", "Apă × 1"],
    },
];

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

interface OrderHistoryPageProps {
    onBackToMenu: () => void;
    onOpenAccount: () => void;
    onOpenProfile: () => void;
}

export default function OrderHistoryPage({
                                             onBackToMenu,
                                             onOpenAccount,
                                             onOpenProfile,
                                         }: OrderHistoryPageProps) {
    const [message, setMessage] = useState("");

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

                    <button className="account-button" onClick={onOpenAccount} type="button">
                        Contul meu
                    </button>

                    <a aria-current="page" className="menu-nav-active" href="#istoric">
                        Istoricul comenzilor
                    </a>

                    <button className="account-button" onClick={onOpenProfile} type="button">
                        Profil și preferințe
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

                <div aria-label="Comenzile mele" className="history-list">
                    {sampleOrders.map((order) => (
                        <article className="history-card" key={order.id}>
                            <div className="history-card-heading">
                                <div>
                                    <p className="history-order-id">Comanda {order.id}</p>
                                    <p className="history-date">{formatDate(order.date)}</p>
                                </div>

                                <span
                                    className={`history-status history-status-${order.status
                                        .toLowerCase()
                                        .replaceAll(" ", "-")}`}
                                >
                  {order.status}
                </span>
                            </div>

                            <ul className="history-items">
                                {order.items.map((item) => (
                                    <li key={item}>{item}</li>
                                ))}
                            </ul>

                            <div className="history-card-footer">
                                <strong>{formatPrice(order.total)}</strong>
                                <button
                                    className="reorder-button"
                                    onClick={() =>
                                        setMessage(
                                            `Comanda ${order.id} va putea fi plasată din nou după conectarea backendului.`,
                                        )
                                    }
                                    type="button"
                                >
                                    Comandă din nou
                                </button>
                            </div>
                        </article>
                    ))}
                </div>

                <p aria-live="polite" className="history-message">
                    {message}
                </p>
            </section>
        </main>
    );
}