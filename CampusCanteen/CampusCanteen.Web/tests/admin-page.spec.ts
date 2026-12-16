import { expect, test, type Page, type Route } from "@playwright/test";

type TestMenuItem = {
  id: string;
  name: string;
  description: string;
  price: number;
};

type TestDailyMenu = {
  id: string;
  date: string;
  orderCutoff: string;
  isPublished: boolean;
  entries: Array<{
    id: string;
    menuItemId: string;
    initialStock: number;
    availableStock: number;
    version: number;
  }>;
};

const initialItems: TestMenuItem[] = [
  {
    id: "dish-soup",
    name: "Ciorbă de legume",
    description: "Ciorbă cu legume proaspete.",
    price: 12.5,
  },
];

function makeAdminToken(role = "CanteenAdmin") {
  const payload = btoa(JSON.stringify({ role }));
  return `header.${payload}.signature`;
}

async function prepareAdmin(
  page: Page,
  options: {
    role?: string;
    items?: TestMenuItem[];
    menus?: TestDailyMenu[];
    failReads?: boolean;
    rejectDelete?: boolean;
  } = {},
) {
  let items = structuredClone(options.items ?? initialItems);
  let menus = structuredClone(options.menus ?? []);
  let failReads = options.failReads ?? false;
  const requests: Array<{ method: string; path: string; body?: unknown; authorization?: string }> = [];

  await page.addInitScript((token) => {
    sessionStorage.setItem("campusCanteenAccessToken", token);
  }, makeAdminToken(options.role));
  await page.route("**/api/v1/**", async (route: Route) => {
    const request = route.request();
    const url = new URL(request.url());
    const { pathname } = url;
    const method = request.method();
    const body = method === "POST" || method === "PUT" ? request.postDataJSON() : undefined;
    requests.push({ method, path: pathname, body, authorization: request.headers().authorization });

    if (method === "GET" && (pathname === "/api/v1/menu-items" || pathname === "/api/v1/daily-menus")) {
      if (failReads) return route.fulfill({ status: 503, json: { title: "API indisponibil momentan." } });
      return route.fulfill({ json: pathname.endsWith("menu-items") ? items : menus });
    }

    if (method === "GET" && pathname.startsWith("/api/v1/menu-items/")) {
      const item = items.find((candidate) => pathname.endsWith(candidate.id));
      if (!item) return route.fulfill({ status: 404, json: { title: "Preparatul nu a fost găsit." } });
      return route.fulfill({
        json: {
          id: item.id,
          title: item.name,
          description: item.description,
          price: item.price,
          ingredients: ["morcov", "cartof"],
          allergens: ["țelină"],
          imageUrl: null,
        },
      });
    }

    if (method === "POST" && pathname === "/api/v1/menu-items") {
      const input = body as { title: string; description: string; price: number };
      const created = { id: "dish-new", name: input.title, description: input.description, price: input.price };
      items = [...items, created];
      return route.fulfill({ status: 201, json: { id: created.id, title: created.name } });
    }

    if (method === "PUT" && pathname.startsWith("/api/v1/menu-items/")) {
      const id = pathname.split("/").at(-1);
      const input = body as { name: string; description: string; price: number };
      items = items.map((item) => item.id === id ? { ...item, ...input } : item);
      return route.fulfill({ json: { id, ...input } });
    }

    if (method === "DELETE" && pathname.startsWith("/api/v1/menu-items/")) {
      if (options.rejectDelete) {
        return route.fulfill({
          status: 409,
          json: { detail: "Preparatul este folosit într-un meniu și nu poate fi șters." },
        });
      }
      const id = pathname.split("/").at(-1);
      items = items.filter((item) => item.id !== id);
      return route.fulfill({ status: 204, body: "" });
    }

    if (method === "POST" && pathname === "/api/v1/daily-menus") {
      const input = body as { date: string; orderCutoff: string };
      const created: TestDailyMenu = {
        id: "menu-new",
        date: input.date,
        orderCutoff: input.orderCutoff,
        isPublished: false,
        entries: [],
      };
      menus = [...menus, created];
      return route.fulfill({ status: 201, json: created });
    }

    if (method === "PUT" && pathname.startsWith("/api/v1/daily-menus/")) {
      const id = pathname.split("/").at(-1);
      const input = body as { date: string; orderCutoff: string; entries: TestDailyMenu["entries"] };
      menus = menus.map((menu) => menu.id === id
        ? {
            ...menu,
            date: input.date,
            orderCutoff: input.orderCutoff,
            entries: input.entries.map((entry, index) => ({
              id: `entry-${index + 1}`,
              menuItemId: entry.menuItemId,
              initialStock: entry.initialStock,
              availableStock: entry.initialStock,
              version: 1,
            })),
          }
        : menu);
      return route.fulfill({ json: menus.find((menu) => menu.id === id) });
    }

    if (method === "POST" && pathname.endsWith("/publish")) {
      const id = pathname.split("/").at(-2);
      menus = menus.map((menu) => menu.id === id ? { ...menu, isPublished: true } : menu);
      return route.fulfill({ json: { id, isPublished: true } });
    }

    if (pathname === "/api/v1/daily-menus" && method === "GET")
      return route.fulfill({ json: menus });

    return route.fulfill({ json: [] });
  });

  await page.goto("/");
  if (options.role === "Student") return { requests };

  await page.getByRole("button", { name: "Administrare" }).click();
  await expect(page.getByRole("heading", { name: "Panou de administrare." })).toBeVisible();
  return {
    requests,
    allowReads: () => { failReads = false; },
  };
}

test("admin navigation is hidden from students", async ({ page }) => {
  await prepareAdmin(page, { role: "Student" });
  await expect(page.getByRole("button", { name: "Administrare" })).toHaveCount(0);
});

test("admin shows empty states when the catalog and menu list are empty", async ({ page }) => {
  await prepareAdmin(page, { items: [], menus: [] });
  await expect(page.getByText("Catalogul este gol")).toBeVisible();
  await expect(page.getByText("Nu există meniuri zilnice")).toBeVisible();
});

test("admin reports API failures and can retry loading", async ({ page }) => {
  const { allowReads } = await prepareAdmin(page, { failReads: true });
  await expect(page.getByRole("alert")).toContainText("API indisponibil momentan.");

  allowReads();
  await page.getByRole("button", { name: "Încearcă din nou" }).click();
  await expect(page.getByText("Ciorbă de legume")).toBeVisible();
});

test("admin creates a dish and sends the authenticated request", async ({ page }) => {
  const { requests } = await prepareAdmin(page);
  await page.getByLabel("Nume", { exact: true }).fill("Paste cu ciuperci");
  await page.getByLabel("Preț (RON)").fill("18.5");
  await page.getByLabel("Descriere", { exact: true }).fill("Paste cu ciuperci proaspete.");
  await page.getByLabel("Ingrediente, separate prin virgulă").fill("paste, ciuperci");
  await page.getByLabel("Alergeni, separați prin virgulă").fill("gluten");
  await page.getByRole("button", { name: "Adaugă preparatul", exact: true }).click();

  await expect(page.getByText("Paste cu ciuperci", { exact: true })).toBeVisible();
  await expect(page.getByRole("status")).toContainText("Preparatul a fost adăugat.");
  const createRequest = requests.find((request) => request.method === "POST" && request.path === "/api/v1/menu-items");
  expect(createRequest?.authorization).toBe(`Bearer ${makeAdminToken()}`);
  expect(createRequest?.body).toMatchObject({
    title: "Paste cu ciuperci",
    price: 18.5,
    ingredients: ["paste", "ciuperci"],
    allergens: ["gluten"],
  });
});

test("admin edits and deletes a dish", async ({ page }) => {
  const { requests } = await prepareAdmin(page);
  await page.getByRole("button", { name: "Editează" }).click();
  await expect(page.getByLabel("Nume", { exact: true })).toHaveValue("Ciorbă de legume");
  await expect(page.getByLabel("Ingrediente, separate prin virgulă")).toHaveValue("morcov, cartof");
  await expect(page.getByLabel("Ingrediente, separate prin virgulă")).toHaveAttribute("readonly", "");
  await expect(page.getByLabel("Alergeni, separați prin virgulă")).toHaveValue("țelină");
  await expect(page.getByLabel("Alergeni, separați prin virgulă")).toHaveAttribute("readonly", "");
  await page.getByLabel("Nume", { exact: true }).fill("Ciorbă de legume cu leuștean");
  await page.getByRole("button", { name: "Salvează modificările" }).click();

  await expect(page.getByText("Ciorbă de legume cu leuștean")).toBeVisible();
  expect(requests.some((request) => request.method === "PUT" && request.path === "/api/v1/menu-items/dish-soup")).toBe(true);

  let confirmationMessage = "";
  page.once("dialog", (dialog) => {
    confirmationMessage = dialog.message();
    void dialog.accept();
  });
  await page.getByRole("button", { name: "Șterge" }).click();
  expect(confirmationMessage).toContain("Ciorbă de legume cu leuștean");
  await expect(page.getByText("Preparatul a fost șters.")).toBeVisible();
  await expect(page.getByText("Ciorbă de legume cu leuștean")).toHaveCount(0);
  expect(requests.some((request) => request.method === "DELETE" && request.path === "/api/v1/menu-items/dish-soup")).toBe(true);
});

test("admin can cancel dish deletion", async ({ page }) => {
  const { requests } = await prepareAdmin(page);
  let confirmationShown = false;
  page.once("dialog", (dialog) => {
    confirmationShown = dialog.type() === "confirm";
    void dialog.dismiss();
  });

  await page.getByRole("button", { name: "Șterge" }).click();

  expect(confirmationShown).toBe(true);
  await expect(page.getByText("Ciorbă de legume", { exact: true })).toBeVisible();
  expect(requests.some((request) => request.method === "DELETE")).toBe(false);
});

test("admin keeps a dish and shows the API conflict when deletion is refused", async ({ page }) => {
  const { requests } = await prepareAdmin(page, { rejectDelete: true });
  page.once("dialog", (dialog) => void dialog.accept());

  await page.getByRole("button", { name: "Șterge" }).click();

  await expect(page.getByRole("alert")).toContainText("Preparatul este folosit într-un meniu și nu poate fi șters.");
  await expect(page.getByText("Ciorbă de legume", { exact: true })).toBeVisible();
  expect(requests.some((request) => request.method === "DELETE" && request.path === "/api/v1/menu-items/dish-soup")).toBe(true);
});

test("admin creates a menu, saves dish stock, then publishes it", async ({ page }) => {
  const { requests } = await prepareAdmin(page);
  await page.getByLabel("Data meniului").fill("2099-06-16");
  await page.getByLabel("Ora limită pentru comenzi").fill("10:30");
  await page.getByRole("button", { name: "Creează ciornă" }).click();
  await expect(page.getByText("Meniul zilnic a fost creat ca ciornă.")).toBeVisible();

  await page.getByLabel("Preparat", { exact: true }).selectOption("dish-soup");
  await page.getByLabel("Stoc inițial").fill("7");
  await page.getByRole("button", { name: "Adaugă în meniu" }).click();
  await page.getByRole("button", { name: "Salvează preparatele și stocurile" }).click();
  await expect(page.getByText("Ciorbă de legume", { exact: true })).toHaveCount(2);
  await expect(page.getByRole("button", { name: "Publică meniul" })).toBeVisible();

  await page.getByRole("button", { name: "Publică meniul" }).click();
  await expect(page.getByRole("status")).toContainText("Meniul a fost publicat.");
  await expect(page.getByText(/Publicat · Comenzi până la 10:30/)).toBeVisible();

  const createRequest = requests.find((request) => request.method === "POST" && request.path === "/api/v1/daily-menus");
  expect(createRequest?.body).toEqual({ date: "2099-06-16", orderCutoff: "10:30:00" });
  const updateRequest = requests.find((request) => request.method === "PUT" && request.path === "/api/v1/daily-menus/menu-new");
  expect(updateRequest?.body).toMatchObject({ entries: [{ menuItemId: "dish-soup", initialStock: 7 }] });
  expect(requests.some((request) => request.method === "POST" && request.path === "/api/v1/daily-menus/menu-new/publish")).toBe(true);
});
