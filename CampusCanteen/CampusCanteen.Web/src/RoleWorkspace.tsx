import AdminPage from "./AdminPage";
import CampusNavigation, { type CampusNavigationContext } from "./CampusNavigation";
import DailyReportPage from "./DailyReportPage";
import ForecastPage from "./ForecastPage";
import KitchenPage from "./KitchenPage";
import BrandMark from "./components/BrandMark";

type RoleWorkspaceProps = {
  page: string;
  accessToken: string;
  isKitchenStaff: boolean;
  isCanteenAdmin: boolean;
  navigation: CampusNavigationContext;
  onNavigate: (page: "menu" | "kitchen" | "forecast" | "daily-report" | "admin") => void;
};

export default function RoleWorkspace({
  page,
  accessToken,
  isKitchenStaff,
  isCanteenAdmin,
  navigation,
  onNavigate,
}: RoleWorkspaceProps) {
  if (isKitchenStaff) {
    const activePage = page === "forecast" || page === "daily-report" ? page : "kitchen";
    return (
      <main className={`${activePage}-page`}>
        <header className="kitchen-header">
          <a className="brand" href="#bucatarie" onClick={(event) => { event.preventDefault(); onNavigate("kitchen"); }}>
            <BrandMark /><span>Cantina Campus</span>
          </a>
          <CampusNavigation activePage={activePage} {...navigation} />
        </header>
        {activePage === "kitchen" && <KitchenPage accessToken={accessToken} />}
        {activePage === "forecast" && <ForecastPage accessToken={accessToken} />}
        {activePage === "daily-report" && <DailyReportPage accessToken={accessToken} />}
      </main>
    );
  }

  if (isCanteenAdmin && page === "admin") {
    return (
      <main className="admin-workspace">
        <header className="site-header menu-header">
          <a aria-label="Cantina Campus" className="brand" href="#meniu" onClick={(event) => { event.preventDefault(); onNavigate("menu"); }}>
            <BrandMark /><span>Cantina Campus</span>
          </a>
          <CampusNavigation activePage="admin" {...navigation} />
        </header>
        <AdminPage accessToken={accessToken} />
      </main>
    );
  }

  return null;
}
