import MenuPage from "./MenuPage";
import NotificationsPage from "./NotificationsPage";
import OrderHistoryPage from "./OrderHistoryPage";
import ProfilePage from "./ProfilePage";
import type { CampusNavigationContext } from "./CampusNavigation";
import type { Favorites } from "./menu/useFavorites";

type StudentPageContentProps = {
  page: string;
  accessToken: string;
  session: { accessToken: string; email: string } | null;
  favorites: Favorites;
  reorderOrderId: string | null;
  notificationOrderId: string | null;
  navigation: CampusNavigationContext;
  onReorderHandled: () => void;
  onReorder: (orderId: string) => void;
  onOpenAccount: () => void;
  onOpenOrder: (orderId: string) => void;
  onSessionExpired: () => void;
};

export default function StudentPageContent({
  page,
  accessToken,
  session,
  favorites,
  reorderOrderId,
  notificationOrderId,
  navigation,
  onReorderHandled,
  onReorder,
  onOpenAccount,
  onOpenOrder,
  onSessionExpired,
}: StudentPageContentProps) {
  return (
    <>
      <div aria-hidden={page !== "menu"} className={`menu-view ${page === "menu" ? "is-active" : ""}`}>
        <MenuPage
          favorites={favorites}
          accessToken={accessToken}
          reorderOrderId={reorderOrderId}
          onReorderHandled={onReorderHandled}
          navigation={navigation}
          onSessionExpired={onSessionExpired}
        />
      </div>

      {page === "history" && (
        <OrderHistoryPage
          accessToken={accessToken}
          focusOrderId={notificationOrderId}
          navigation={navigation}
          onReorder={onReorder}
        />
      )}
      {page === "profile" && (
        <ProfilePage favorites={favorites} session={session} navigation={navigation} />
      )}
      {page === "notifications" && (
        <NotificationsPage
          accessToken={accessToken}
          navigation={navigation}
          onOpenAccount={onOpenAccount}
          onOpenOrder={onOpenOrder}
          onSessionExpired={onSessionExpired}
        />
      )}
    </>
  );
}
