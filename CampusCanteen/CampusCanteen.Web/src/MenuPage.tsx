import { useEffect, useMemo, useState } from "react";
import {
  getDailyMenus,
  getMenuItem,
  getPickupWindows,
  readApiError,
  type DailyMenu,
  type MenuDish,
  type PickupWindow,
} from "./api/menu";
import { ApiError } from "./api/client";
import { placeOrder, type PlaceOrderRequest } from "./api/orders";
import { filterDishes, paginateDishes } from "./menu/catalog";
import { DishCard } from "./menu/DishCard";
import { DishImage } from "./menu/DishImage";
import { MenuDialog, ResponsiveCart } from "./menu/MenuDialog";
import "./menu/menu-ordering.css";

interface MenuPageProps {
  accessToken?: string;
  reorderOrderId: string | null;
  onReorderHandled: () => void;
  onOpenAccount: () => void;
  onOpenHistory: () => void;
  onOpenNotifications: () => void;
  onOpenKitchen: () => void;
  onOpenForecast: () => void;
  onOpenDailyReport: () => void;
  isKitchenStaff: boolean;
  onOpenProfile: () => void;
  onSessionExpired: () => void;
  onSignOut: () => void;
}

interface CartLine {
  dish: MenuDish;
  quantity: number;
}

interface ReorderPreviewResponse {
  dailyMenuId: string;
  lines: Array<{
    dailyMenuEntryId: string;
    menuItemId: string;
    menuItemName: string;
    quantity: number;
  }>;
  unavailableItems: Array<{
    menuItemId: string;
    menuItemName: string;
    requestedQuantity: number;
    availableStock: number;
    reason: string;
  }>;
}

interface AllergenWarning {
  matches: Record<string, string[]>;
  confirmation: string;
  orderFingerprint: string;
}

type LayoutMode = "grid" | "list";

function isAllergenWarning(
  value: unknown,
): value is Pick<AllergenWarning, "matches" | "confirmation"> {
  if (!value || typeof value !== "object") return false;
  const warning = value as Record<string, unknown>;
  if (
    typeof warning.confirmation !== "string" ||
    !warning.matches ||
    typeof warning.matches !== "object" ||
    Array.isArray(warning.matches)
  ) {
    return false;
  }
  return Object.values(warning.matches).every(
    (allergens) =>
      Array.isArray(allergens) &&
      allergens.every((allergen) => typeof allergen === "string"),
  );
}

function getCampusDate(): string {
  const parts = new Intl.DateTimeFormat("en-CA", {
    day: "2-digit",
    month: "2-digit",
    timeZone: "Europe/Bucharest",
    year: "numeric",
  }).formatToParts(new Date());
  const year = parts.find((part) => part.type === "year")?.value;
  const month = parts.find((part) => part.type === "month")?.value;
  const day = parts.find((part) => part.type === "day")?.value;

  if (!year || !month || !day) {
    throw new Error("Nu am putut determina data locală.");
  }
  return `${year}-${month}-${day}`;
}

function formatMenuDate(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", {
    weekday: "long",
    day: "numeric",
    month: "long",
    year: "numeric",
  }).format(new Date(`${value}T12:00:00`));
}

function formatTime(value: string): string {
  return new Intl.DateTimeFormat("ro-RO", {
    hour: "2-digit",
    minute: "2-digit",
    timeZone: "Europe/Bucharest",
  }).format(new Date(value));
}

function formatPrice(value: number): string {
  return new Intl.NumberFormat("ro-RO", {
    style: "currency",
    currency: "RON",
    maximumFractionDigits: 2,
  }).format(value);
}

function getErrorMessage(error: unknown): string {
  if (error instanceof TypeError) {
    return "Nu s-a putut contacta API-ul. Verifică dacă serverul rulează.";
  }
  return error instanceof Error
    ? error.message
    : "A apărut o eroare neașteptată.";
}

export default function MenuPage({
  accessToken,
  reorderOrderId,
  onReorderHandled,
  onOpenAccount,
  onOpenHistory,
  onOpenNotifications,
  onOpenProfile,
  onOpenKitchen,
  onOpenForecast,
  onOpenDailyReport,
  isKitchenStaff,
  onSessionExpired,
  onSignOut,
}: MenuPageProps) {
  const [menus, setMenus] = useState<DailyMenu[]>([]);
  const [selectedMenuId, setSelectedMenuId] = useState("");
  const [dishes, setDishes] = useState<MenuDish[]>([]);
  const [dishesMenuId, setDishesMenuId] = useState("");
  const [pickupWindows, setPickupWindows] = useState<PickupWindow[]>([]);
  const [selectedWindowId, setSelectedWindowId] = useState("");
  const [cart, setCart] = useState<CartLine[]>([]);
  const [layoutMode, setLayoutMode] = useState<LayoutMode>("grid");
  const [loadingMenus, setLoadingMenus] = useState(true);
  const [loadingDishes, setLoadingDishes] = useState(false);
  const [loadingWindows, setLoadingWindows] = useState(false);
  const [menuError, setMenuError] = useState("");
  const [windowError, setWindowError] = useState("");
  const [orderMessage, setOrderMessage] = useState("");
  const [placingOrder, setPlacingOrder] = useState(false);
  const [allergenWarning, setAllergenWarning] =
    useState<AllergenWarning | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [search, setSearch] = useState("");
  const [availableOnly, setAvailableOnly] = useState(false);
  const [excludedAllergens, setExcludedAllergens] = useState<string[]>([]);
  const [page, setPage] = useState(1);
  const [detailsDish, setDetailsDish] = useState<MenuDish | null>(null);
  const [cartOpen, setCartOpen] = useState(false);
  const [cartFeedback, setCartFeedback] = useState("");

  const filteredDishes = useMemo(
    () =>
      filterDishes(dishes, {
        search,
        availableOnly,
        excludedAllergens,
      }),
    [dishes, search, availableOnly, excludedAllergens],
  );
  const catalog = paginateDishes(filteredDishes, page, 9);
  const allergens = useMemo(
    () =>
      [...new Set(dishes.flatMap((dish) => dish.item.allergens))].sort((a, b) =>
        a.localeCompare(b, "ro"),
      ),
    [dishes],
  );

  function resetFilters() {
    setSearch("");
    setAvailableOnly(false);
    setExcludedAllergens([]);
    setPage(1);
  }

  function openCart() {
    if (window.matchMedia("(max-width: 900px)").matches) setCartOpen(true);
    else document.getElementById("comanda")?.focus();
  }

  const selectedMenu = menus.find((menu) => menu.id === selectedMenuId) ?? null;
  const selectedWindow =
    pickupWindows.find((window) => window.id === selectedWindowId) ?? null;

  const cartCount = useMemo(
    () => cart.reduce((total, line) => total + line.quantity, 0),
    [cart],
  );
  const cartTotal = useMemo(
    () =>
      cart.reduce(
        (total, line) => total + line.dish.item.price * line.quantity,
        0,
      ),
    [cart],
  );

  useEffect(() => {
    const controller = new AbortController();
    setLoadingMenus(true);
    setMenuError("");

    getDailyMenus(controller.signal)
      .then((result) => {
        const today = getCampusDate();
        const availableMenus = result
          .filter((menu) => menu.isPublished && menu.date >= today)
          .sort((left, right) => left.date.localeCompare(right.date));
        setMenus(availableMenus);
        setSelectedMenuId((current) =>
          availableMenus.some((menu) => menu.id === current)
            ? current
            : ((
                availableMenus.find((menu) => menu.date === today) ??
                availableMenus[0]
              )?.id ?? ""),
        );
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setMenuError(getErrorMessage(error));
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoadingMenus(false);
      });

    return () => controller.abort();
  }, [reloadKey]);

  useEffect(() => {
    setAllergenWarning(null);
    setDetailsDish(null);
    setPage(1);
    if (!selectedMenu) {
      setDishes([]);
      setPickupWindows([]);
      setSelectedWindowId("");
      setCart([]);
      return;
    }

    const controller = new AbortController();
    const itemIds = [
      ...new Set(selectedMenu.entries.map((entry) => entry.menuItemId)),
    ];

    setLoadingDishes(true);
    setMenuError("");
    setDishes([]);
    setDishesMenuId("");
    setCart([]);
    Promise.all(itemIds.map((id) => getMenuItem(id, controller.signal)))
      .then((items) => {
        const itemsById = new Map(items.map((item) => [item.id, item]));
        const menuDishes = selectedMenu.entries.map((entry) => {
          const item = itemsById.get(entry.menuItemId);
          if (!item) {
            throw new Error(
              `Lipsește detaliul preparatului ${entry.menuItemId}.`,
            );
          }
          return {
            entryId: entry.id,
            item,
            availableStock: entry.availableStock,
          };
        });
        if (!controller.signal.aborted) {
          setDishes(menuDishes);
          setDishesMenuId(selectedMenu.id);
        }
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setMenuError(getErrorMessage(error));
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoadingDishes(false);
      });

    setLoadingWindows(true);
    setWindowError("");
    setPickupWindows([]);
    setSelectedWindowId("");
    getPickupWindows(selectedMenu.date, controller.signal)
      .then((windows) => {
        if (!controller.signal.aborted) setPickupWindows(windows);
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setWindowError(getErrorMessage(error));
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoadingWindows(false);
      });

    return () => controller.abort();
  }, [selectedMenu]);

  useEffect(() => {
    if (!reorderOrderId || !selectedMenu || dishesMenuId !== selectedMenu.id)
      return;

    const orderId = reorderOrderId;
    const currentMenu = selectedMenu;
    const currentDishes = dishes;
    const controller = new AbortController();

    async function prepareReorder() {
      if (!accessToken) {
        setOrderMessage(
          "Autentifică-te pentru a pregăti o comandă din istoric.",
        );
        onReorderHandled();
        return;
      }

      setOrderMessage(
        "Se verifică preparatele și stocul din meniul selectat...",
      );

      try {
        const response = await fetch(
          `/api/v1/orders/${encodeURIComponent(orderId)}/reorder-preview`,
          {
            method: "POST",
            headers: {
              Authorization: `Bearer ${accessToken}`,
              "Content-Type": "application/json",
            },
            body: JSON.stringify({ dailyMenuId: currentMenu.id }),
            signal: controller.signal,
          },
        );

        if (!response.ok) throw await readApiError(response);

        const preview = (await response.json()) as ReorderPreviewResponse;
        const dishesByEntryId = new Map(
          currentDishes.map((dish) => [dish.entryId, dish]),
        );
        const nextCart = preview.lines.flatMap((line) => {
          const dish = dishesByEntryId.get(line.dailyMenuEntryId);
          return dish ? [{ dish, quantity: line.quantity }] : [];
        });
        setCart(nextCart);

        const unavailable = preview.unavailableItems
          .map((item) => `${item.menuItemName}: ${item.reason}`)
          .join(" ");
        if (nextCart.length === 0) {
          setOrderMessage(
            unavailable ||
              "Niciun preparat din comanda inițială nu este disponibil în meniul selectat.",
          );
        } else if (unavailable) {
          setOrderMessage(
            `Am adăugat preparatele disponibile. Nu am inclus: ${unavailable}`,
          );
        } else {
          setOrderMessage(
            "Preparatele au fost adăugate în coș. Alege un interval și plasează comanda.",
          );
        }
      } catch (error) {
        if (!controller.signal.aborted) setOrderMessage(getErrorMessage(error));
      } finally {
        if (!controller.signal.aborted) onReorderHandled();
      }
    }

    void prepareReorder();
    return () => controller.abort();
  }, [
    accessToken,
    dishes,
    dishesMenuId,
    onReorderHandled,
    reorderOrderId,
    selectedMenu,
  ]);

  function updateQuantity(dish: MenuDish, change: 1 | -1) {
    if (placingOrder) return;
    const currentQuantity =
      cart.find((line) => line.dish.entryId === dish.entryId)?.quantity ?? 0;
    if (
      (change > 0 && currentQuantity >= dish.availableStock) ||
      (change < 0 && currentQuantity === 0)
    )
      return;
    setCartFeedback(
      change > 0
        ? `Am adaugat o portie de ${dish.item.title}.`
        : `Am eliminat o portie de ${dish.item.title}.`,
    );
    setOrderMessage("");
    setAllergenWarning(null);
    setCart((current) => {
      const line = current.find((item) => item.dish.entryId === dish.entryId);
      if (!line && change > 0) {
        if (dish.availableStock < 1) return current;
        return [...current, { dish, quantity: 1 }];
      }

      return current
        .map((item) => {
          if (item.dish.entryId !== dish.entryId) return item;
          const quantity = Math.min(
            item.dish.availableStock,
            item.quantity + change,
          );
          return { ...item, quantity };
        })
        .filter((item) => item.quantity > 0);
    });
  }

  async function handlePlaceOrder(
    allergenConfirmation?: string,
    expectedFingerprint?: string,
  ) {
    if (placingOrder) return;
    if (!cart.length) {
      setOrderMessage(
        "Adaugă cel puțin un preparat înainte să plasezi comanda.",
      );
      return;
    }
    if (!selectedMenu) {
      setOrderMessage("Selectează un meniu înainte să plasezi comanda.");
      return;
    }
    if (!selectedWindow) {
      setOrderMessage(
        "Selectează un interval de ridicare înainte să plasezi comanda.",
      );
      return;
    }
    if (!accessToken) {
      setOrderMessage("Autentifică-te pentru a plasa comanda.");
      return;
    }

    setPlacingOrder(true);
    setOrderMessage("");
    setAllergenWarning(null);
    const request: PlaceOrderRequest = {
      dailyMenuId: selectedMenu.id,
      pickupStartsAt: selectedWindow.startsAt,
      pickupEndsAt: selectedWindow.endsAt,
      lines: cart.map(({ dish, quantity }) => ({
        dailyMenuEntryId: dish.entryId,
        quantity,
      })),
    };
    const orderFingerprint = JSON.stringify(request);
    if (expectedFingerprint && expectedFingerprint !== orderFingerprint) {
      setOrderMessage(
        "Comanda s-a modificat. Verifică din nou avertizarea înainte de confirmare.",
      );
      setPlacingOrder(false);
      return;
    }

    try {
      const response = await placeOrder(accessToken, {
        ...request,
        ...(allergenConfirmation ? { allergenConfirmation } : {}),
      });
      setCart([]);
      setSelectedWindowId("");
      setCartFeedback("Comanda a fost plasata cu succes.");
      setOrderMessage(
        `Comanda a fost plasată cu succes. Număr comandă: ${response.orderId}`,
      );
      setReloadKey((key) => key + 1);
    } catch (error) {
      if (error instanceof ApiError && error.status === 401) {
        setOrderMessage("Sesiunea a expirat. Autentifică-te din nou.");
        setCartOpen(false);
        onSessionExpired();
      } else if (error instanceof ApiError && error.status === 409) {
        if (isAllergenWarning(error.responseBody)) {
          setAllergenWarning({
            ...error.responseBody,
            orderFingerprint,
          });
          setOrderMessage("Comanda conține alergeni salvați în profilul tău.");
        } else {
          setOrderMessage(
            "Stocul sau intervalul s-a schimbat. Meniul va fi actualizat; verifică selecția și încearcă din nou.",
          );
          setReloadKey((key) => key + 1);
        }
      } else {
        setOrderMessage(getErrorMessage(error));
      }
    } finally {
      setPlacingOrder(false);
    }
  }

  const availableWindows = pickupWindows.filter(
    (window) => window.isAvailable && window.availableSeats > 0,
  );

  return (
    <main className="menu-page ordering-page">
      <header className="menu-header">
        <a aria-label="Cantina Campus" className="brand" href="#meniu">
          <span aria-hidden="true" className="brand-mark">
            <svg fill="none" viewBox="0 0 24 24">
              <path d="M7 3v7m4-7v7M7 7h4m-2 0v14M17 3v18m0-18c-2 2-3 5-3 8h3" />
            </svg>
          </span>
          <span>Cantina Campus</span>
        </a>
        <nav aria-label="Navigare principală" className="menu-nav">
          <a aria-current="page" className="menu-nav-active" href="#meniu">
            Meniu
          </a>
          <button
            className="account-button"
            onClick={accessToken ? onSignOut : onOpenAccount}
            type="button"
          >
            {accessToken ? "Deconectare" : "Contul meu"}
          </button>
          <button
            className="account-button"
            onClick={onOpenHistory}
            type="button"
          >
            Istoricul comenzilor
          </button>
          <button
            className="account-button"
            onClick={onOpenNotifications}
            type="button"
          >
            Notificări
          </button>
          <button
            className="account-button"
            onClick={onOpenProfile}
            type="button"
          >
            Profil și preferințe
          </button>
          {isKitchenStaff && (
            <>
              <button
                className="account-button"
                onClick={onOpenKitchen}
                type="button"
              >
                Bucătărie
              </button>
              <button
                className="account-button"
                onClick={onOpenForecast}
                type="button"
              >
                Forecast
              </button>
              <button
                className="account-button"
                onClick={onOpenDailyReport}
                type="button"
              >
                Raport zilnic
              </button>
            </>
          )}
        </nav>
        <button
          className="cart-summary-link"
          type="button"
          onClick={openCart}
          aria-label={`Deschide comanda, ${cartCount} produse`}
        >
          <span aria-hidden="true">▢</span>
          <span>Comanda</span>
          <span className="cart-count">{cartCount}</span>
        </button>
      </header>

      <div className="menu-content" id="meniu">
        <section className="menu-main">
          <div className="menu-heading">
            <div className="menu-heading-topline">
              <p className="menu-eyebrow">Meniul cantinei</p>
              {selectedMenu && (
                <span className="availability-badge">
                  <span aria-hidden="true" />
                  Meniu disponibil
                </span>
              )}
            </div>
            <h1>
              Pauza buna incepe aici<span>.</span>
            </h1>
            <p className="catalog-intro">
              Alege ceva pe gustul tau. Noi pregatim, tu te bucuri de pauza.
            </p>
            <div className="menu-date-row">
              {selectedMenu && <span>{formatMenuDate(selectedMenu.date)}</span>}
              {selectedMenu && (
                <>
                  <span aria-hidden="true" className="date-separator">
                    ·
                  </span>
                  <span>
                    Comenzile până la {selectedMenu.orderCutoff.slice(0, 5)}
                  </span>
                </>
              )}
              {menus.length > 1 && (
                <label className="menu-date-select">
                  <span className="visually-hidden">Alege data meniului</span>
                  <select
                    disabled={placingOrder}
                    onChange={(event) => {
                      setSelectedMenuId(event.target.value);
                      setOrderMessage("");
                    }}
                    value={selectedMenuId}
                  >
                    {menus.map((menu) => (
                      <option key={menu.id} value={menu.id}>
                        {formatMenuDate(menu.date)}
                      </option>
                    ))}
                  </select>
                </label>
              )}
            </div>
          </div>

          <section
            className="catalog-filters"
            aria-label="Cauta si filtreaza preparatele"
          >
            <label className="catalog-search">
              <span>Cauta un preparat</span>
              <input
                type="search"
                placeholder="De ce ti-e pofta?"
                value={search}
                onChange={(event) => {
                  setSearch(event.target.value);
                  setPage(1);
                }}
              />
            </label>
            <label className="catalog-availability">
              <input
                type="checkbox"
                checked={availableOnly}
                onChange={(event) => {
                  setAvailableOnly(event.target.checked);
                  setPage(1);
                }}
              />
              Doar disponibile
            </label>
            <details className="catalog-allergen-filter">
              <summary>
                Exclude alergeni{" "}
                {excludedAllergens.length > 0 &&
                  `(${excludedAllergens.length})`}
              </summary>
              <fieldset>
                <legend>Ascunde preparatele care contin:</legend>
                {allergens.length === 0 && (
                  <p>Nu sunt alergeni declarati in acest meniu.</p>
                )}
                {allergens.map((allergen) => (
                  <label key={allergen}>
                    <input
                      type="checkbox"
                      checked={excludedAllergens.includes(allergen)}
                      onChange={(event) => {
                        setExcludedAllergens((current) =>
                          event.target.checked
                            ? [...current, allergen]
                            : current.filter((value) => value !== allergen),
                        );
                        setPage(1);
                      }}
                    />
                    {allergen}
                  </label>
                ))}
                <p>
                  Filtrul foloseste alergenii declarati. Verifica detaliile
                  inainte de a comanda.
                </p>
              </fieldset>
            </details>
            {(search || availableOnly || excludedAllergens.length > 0) && (
              <button
                type="button"
                className="catalog-reset"
                onClick={resetFilters}
              >
                Reseteaza filtrele
              </button>
            )}
          </section>

          <div className="menu-toolbar">
            <p>
              {filteredDishes.length}{" "}
              {filteredDishes.length === 1 ? "preparat" : "preparate"} din{" "}
              {dishes.length}
            </p>
            <div aria-label="Mod afișare preparate" className="layout-switch">
              <button
                aria-label="Afișare în grilă"
                aria-pressed={layoutMode === "grid"}
                className={layoutMode === "grid" ? "selected" : ""}
                onClick={() => setLayoutMode("grid")}
                type="button"
              >
                ▦
              </button>
              <button
                aria-label="Afișare listă"
                aria-pressed={layoutMode === "list"}
                className={layoutMode === "list" ? "selected" : ""}
                onClick={() => setLayoutMode("list")}
                type="button"
              >
                ☷
              </button>
            </div>
          </div>

          {menuError && (
            <div className="menu-state menu-state-error" role="alert">
              <h2>Meniul nu s-a putut încărca.</h2>
              <p>{menuError}</p>
              <button
                className="secondary-button"
                onClick={() => setReloadKey((key) => key + 1)}
                type="button"
              >
                Încearcă din nou
              </button>
            </div>
          )}

          {loadingMenus || loadingDishes ? (
            <div aria-live="polite" className="menu-state">
              <span className="loading-spinner" />
              <p>Se încarcă meniul...</p>
            </div>
          ) : menuError ? null : !selectedMenu ? (
            <div className="menu-state">
              <h2>Nu există meniuri publicate momentan.</h2>
              <p>Revino mai târziu pentru a vedea meniurile disponibile.</p>
            </div>
          ) : dishes.length === 0 ? (
            <div className="menu-state">
              <h2>Meniul nu conține preparate.</h2>
            </div>
          ) : (
            <>
              {filteredDishes.length === 0 ? (
                <div className="menu-state">
                  <h2>Niciun preparat nu corespunde filtrelor.</h2>
                  <p>Cosul tau este pastrat. Poti incerca alta cautare.</p>
                  <button
                    className="secondary-button"
                    type="button"
                    onClick={resetFilters}
                  >
                    Arata toate preparatele
                  </button>
                </div>
              ) : (
                <div className={`dish-list dish-list-${layoutMode}`}>
                  {catalog.items.map((dish) => (
                    <DishCard
                      key={dish.entryId}
                      dish={dish}
                      quantity={
                        cart.find((line) => line.dish.entryId === dish.entryId)
                          ?.quantity ?? 0
                      }
                      price={formatPrice(dish.item.price)}
                      placingOrder={placingOrder}
                      onDetails={setDetailsDish}
                      onQuantityChange={updateQuantity}
                    />
                  ))}
                </div>
              )}
              {filteredDishes.length > 0 && (
                <nav
                  className="catalog-pagination"
                  aria-label="Paginare preparate"
                >
                  <button
                    type="button"
                    disabled={catalog.page <= 1}
                    onClick={() => setPage(catalog.page - 1)}
                  >
                    Inapoi
                  </button>
                  <span aria-live="polite">
                    Pagina {catalog.page} din {catalog.pageCount}
                  </span>
                  <button
                    type="button"
                    disabled={catalog.page >= catalog.pageCount}
                    onClick={() => setPage(catalog.page + 1)}
                  >
                    Inainte
                  </button>
                </nav>
              )}
            </>
          )}

          <p className="menu-disclaimer">
            Preparatele, prețurile și disponibilitatea sunt preluate din meniul
            publicat de cantină.
          </p>
        </section>

        <ResponsiveCart open={cartOpen} onClose={() => setCartOpen(false)}>
          <div className="order-heading">
            <div>
              <p className="menu-eyebrow">Comanda ta</p>
              <h2 id="order-title">
                Comanda ta<span>.</span>
              </h2>
            </div>
            <span className="order-count">
              {cartCount} {cartCount === 1 ? "produs" : "produse"}
            </span>
          </div>

          <div className="order-lines">
            {cart.length === 0 ? (
              <div className="empty-cart">
                <span aria-hidden="true" className="empty-cart-icon">
                  ▢
                </span>
                <strong>Comanda ta este goală</strong>
                <p>Adaugă preparate din meniul zilei.</p>
              </div>
            ) : (
              cart.map(({ dish, quantity }) => (
                <div className="order-line" key={dish.entryId}>
                  <div>
                    <strong>{dish.item.title}</strong>
                    <span>
                      {quantity} × {formatPrice(dish.item.price)}
                    </span>
                  </div>
                  <div className="order-line-actions">
                    <strong>{formatPrice(quantity * dish.item.price)}</strong>
                    <button
                      aria-label={`Elimină o porție de ${dish.item.title}`}
                      disabled={placingOrder}
                      onClick={() => updateQuantity(dish, -1)}
                      type="button"
                    >
                      −
                    </button>
                    <button
                      aria-label={`Adaugă o porție de ${dish.item.title}`}
                      disabled={placingOrder || quantity >= dish.availableStock}
                      onClick={() => updateQuantity(dish, 1)}
                      type="button"
                    >
                      +
                    </button>
                  </div>
                </div>
              ))
            )}
          </div>

          <div className="order-total">
            <span>Total</span>
            <strong>{formatPrice(cartTotal)}</strong>
          </div>

          <div className="pickup-field">
            <label htmlFor="pickup-window">Ora ridicării</label>
            <select
              disabled={
                placingOrder || loadingWindows || availableWindows.length === 0
              }
              id="pickup-window"
              onChange={(event) => {
                setSelectedWindowId(event.target.value);
                setOrderMessage("");
                setAllergenWarning(null);
              }}
              value={selectedWindowId}
            >
              <option value="">
                {loadingWindows
                  ? "Se încarcă intervalele..."
                  : availableWindows.length === 0
                    ? "Nu sunt intervale disponibile"
                    : "Alege un interval"}
              </option>
              {availableWindows.map((window) => (
                <option key={window.id} value={window.id}>
                  {formatTime(window.startsAt)} – {formatTime(window.endsAt)}
                  {` · ${window.availableSeats} locuri`}
                </option>
              ))}
            </select>
            {windowError && (
              <p className="pickup-error" role="alert">
                {windowError}
              </p>
            )}
            {selectedWindow && (
              <p className="pickup-hint">
                {selectedWindow.availableSeats} locuri disponibile în acest
                interval.
              </p>
            )}
          </div>

          {allergenWarning && (
            <section
              aria-label="Avertizare alergeni"
              className="allergen-warning"
              role="alert"
            >
              <strong>Verifică avertizarea despre alergeni</strong>
              <p>
                Comanda conține alergeni salvați în profilul tău. Confirmă doar
                dacă dorești să continui.
              </p>
              <ul>
                {Object.entries(allergenWarning.matches).map(
                  ([dish, allergens]) => (
                    <li key={dish}>
                      <strong>{dish}:</strong> {allergens.join(", ")}
                    </li>
                  ),
                )}
              </ul>
              <button
                className="secondary-button"
                disabled={placingOrder}
                onClick={() =>
                  handlePlaceOrder(
                    allergenWarning.confirmation,
                    allergenWarning.orderFingerprint,
                  )
                }
                type="button"
              >
                Confirmă și plasează comanda
              </button>
            </section>
          )}

          <button
            className="place-order-button"
            disabled={placingOrder}
            onClick={() => void handlePlaceOrder()}
            type="button"
          >
            <span>{placingOrder ? "Se trimite..." : "Plasează comanda"}</span>
            <span aria-hidden="true">⟶</span>
          </button>
          <p aria-live="polite" className="order-message">
            {orderMessage ||
              "Selectează un interval de ridicare pentru a continua cu plasarea comenzii."}
          </p>
        </ResponsiveCart>
      </div>

      <button type="button" className="mobile-cart-bar" onClick={openCart}>
        <span className="cart-count">{cartCount}</span>
        <span>Vezi comanda</span>
        <strong>{formatPrice(cartTotal)}</strong>
      </button>
      <p
        className="cart-feedback"
        role="status"
        aria-live="polite"
        aria-atomic="true"
      >
        {cartFeedback && (
          <span key={`${cartFeedback}-${cartCount}`}>
            {cartFeedback} · {cartCount} in cos
          </span>
        )}
      </p>

      <MenuDialog
        open={detailsDish !== null}
        onClose={() => setDetailsDish(null)}
        labelledBy="dish-detail-title"
      >
        {detailsDish && (
          <article className="dish-details">
            <DishImage item={detailsDish.item} />
            <p className="menu-eyebrow">Din meniul cantinei</p>
            <h2 id="dish-detail-title">{detailsDish.item.title}</h2>
            <p>
              {detailsDish.item.description ||
                "Nu exista o descriere pentru acest preparat."}
            </p>
            <h3>Ingrediente</h3>
            <p>
              {detailsDish.item.ingredients.join(", ") ||
                "Nu sunt ingrediente declarate."}
            </p>
            <h3>Alergeni declarati</h3>
            <p className="dish-allergens">
              {detailsDish.item.allergens.join(", ") ||
                "Nu sunt alergeni declarati. Acest lucru nu garanteaza absenta lor."}
            </p>
            <p>
              {detailsDish.availableStock > 0
                ? `${detailsDish.availableStock} portii disponibile`
                : "Stoc epuizat"}
            </p>
            <div className="dish-detail-purchase">
              <strong>{formatPrice(detailsDish.item.price)}</strong>
              <span aria-live="polite">
                {cart.find((line) => line.dish.entryId === detailsDish.entryId)
                  ?.quantity ?? 0}{" "}
                in cos
              </span>
              <button
                className="place-order-button"
                type="button"
                disabled={
                  placingOrder ||
                  (cart.find(
                    (line) => line.dish.entryId === detailsDish.entryId,
                  )?.quantity ?? 0) >= detailsDish.availableStock
                }
                onClick={() => updateQuantity(detailsDish, 1)}
              >
                Adauga in cos
              </button>
            </div>
          </article>
        )}
      </MenuDialog>
    </main>
  );
}
