export type MainNavigationPage =
  | "menu"
  | "account"
  | "history"
  | "notifications"
  | "profile"
  | "kitchen"
  | "forecast"
  | "daily-report"
  | "admin";

export interface CampusNavigationContext {
  accessToken: string;
  isKitchenStaff: boolean;
  isCanteenAdmin: boolean;
  onNavigate: (page: MainNavigationPage) => void;
  onSignOut: () => void;
}

interface CampusNavigationProps extends CampusNavigationContext {
  activePage: MainNavigationPage;
  unreadCount?: number;
}

export default function CampusNavigation({
  activePage,
  accessToken,
  isKitchenStaff,
  isCanteenAdmin,
  onNavigate,
  onSignOut,
  unreadCount = 0,
}: CampusNavigationProps) {
  function navButton(page: MainNavigationPage, label: string, onClick = () => onNavigate(page)) {
    const active = page === activePage;
    return (
      <button
        aria-current={active ? "page" : undefined}
        className={`account-button${active ? " menu-nav-active" : ""}`}
        onClick={onClick}
        type="button"
      >
        {label}
      </button>
    );
  }

  return (
    <nav aria-label="Navigare principală" className="menu-nav">
      {isKitchenStaff ? (
        <>
          {navButton("kitchen", "Bucătărie")}
          {navButton("forecast", "Forecast")}
          {navButton("daily-report", "Raport zilnic")}
          {navButton("account", "Deconectare", onSignOut)}
        </>
      ) : isCanteenAdmin ? (
        <>
          {navButton("menu", "Meniu")}
          {navButton("admin", "Administrare")}
          {navButton("account", "Deconectare", onSignOut)}
        </>
      ) : (
        <>
          {navButton("menu", "Meniu")}
          {navButton("account", accessToken ? "Deconectare" : "Contul meu", accessToken ? onSignOut : undefined)}
          {navButton("history", "Istoricul comenzilor")}
          {navButton("notifications", unreadCount > 0 ? `Notificări (${unreadCount})` : "Notificări")}
          {navButton("profile", "Profil și preferințe")}
        </>
      )}
    </nav>
  );
}
