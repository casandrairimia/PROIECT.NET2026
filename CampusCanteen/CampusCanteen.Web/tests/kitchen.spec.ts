import { expect, test, type Page, type Route } from "@playwright/test";

type OrderStatus = "Placed" | "Cancelled" | "PickedUp" | "NoShow" | "Ready";

const firstWindow = {
  id: "window-1",
  startsAt: "2099-06-15T09:00:00Z",
  endsAt: "2099-06-15T09:15:00Z",
  capacity: 20,
  availableSeats: 10,
  isAvailable: true,
};
const secondWindow = {
  ...firstWindow,
  id: "window-2",
  startsAt: "2099-06-15T09:15:00Z",
  endsAt: "2099-06-15T09:30:00Z",
};

const line = (name: string, quantity: number, ingredients: string[] = [], allergens: string[] = []) => ({
  dailyMenuEntryId: `entry-${name}`,
  menuItemId: `dish-${name}`,
  name,
  quantity,
  ingredients,
  allergens,
});

const order = (prefix: string, status: OrderStatus | number, lines = [line("Orez", 1)]) => ({
  id: `${prefix}-0000-0000-0000-000000000000`,
  studentId: "student",
  status,
  placedAt: "2099-06-15T06:30:00Z",
  lines,
});

const allStatuses = () => [
  order("aaaaaaaa", "Placed", [line("Supa", 2, ["morcovi", "telina"], ["telina"]), line("Orez", 1)]),
  order("bbbbbbbb", "Ready"),
  order("cccccccc", "PickedUp"),
  order("dddddddd", "NoShow"),
  order("eeeeeeee", "Cancelled"),
];

interface Kitchen {
  windows: unknown[];
  orders: ReturnType<typeof order>[];
  items: Array<{ menuItemId: string; name: string; portions: number }>;
  failOrders: boolean;
  /** Runs before an orders response is sent, to hold it back. */
  beforeOrders?: () => Promise<void>;
  onAction?: (route: Route, orderId: string, action: string) => Promise<void>;
  orderRequests: string[];
  windowDates: string[];
  onPickupCode?: (route: Route, step: string, code: string) => Promise<void>;
  actions: string[];
}

async function openKitchen(page: Page, overrides: Partial<Kitchen> = {}) {
  const kitchen: Kitchen = {
    windows: [firstWindow, secondWindow],
    orders: allStatuses(),
    items: [],
    failOrders: false,
    orderRequests: [],
    windowDates: [],
    actions: [],
    ...overrides,
  };
  const token = `header.${Buffer.from(JSON.stringify({ role: "KitchenStaff" })).toString("base64url")}.signature`;
  await page.addInitScript(
    (value) => sessionStorage.setItem("campusCanteenAccessToken", value),
    token,
  );
  await page.route(
    (url) => url.pathname.startsWith("/api/"),
    async (route) => {
      const url = new URL(route.request().url());
      const startsAt = url.searchParams.get("startsAt") ?? "";
      const slot = { pickupWindowId: "window", startsAt, endsAt: startsAt };
      if (url.pathname === "/api/pickup-windows") {
        kitchen.windowDates.push(url.searchParams.get("date") ?? "");
        return route.fulfill({ json: kitchen.windows });
      }
      if (url.pathname === "/api/v1/kitchen/stock/low")
        return route.fulfill({ json: { threshold: 5, items: [] } });
      if (url.pathname === "/api/v1/kitchen/orders/summary")
        return route.fulfill({ json: { ...slot, items: kitchen.items } });
      if (url.pathname === "/api/v1/kitchen/orders") {
        kitchen.orderRequests.push(startsAt);
        await kitchen.beforeOrders?.();
        return kitchen.failOrders
          ? route.fulfill({ status: 500, json: { title: "Baza de date nu răspunde." } })
          : route.fulfill({ json: { ...slot, orders: kitchen.orders } });
      }
      const step = url.pathname.match(/^\/api\/v1\/kitchen\/orders\/(verify|confirm)-pickup$/)?.[1];
      if (step && kitchen.onPickupCode)
        return kitchen.onPickupCode(route, step, route.request().postDataJSON().code);
      const action = url.pathname.match(/^\/api\/v1\/kitchen\/orders\/([^/]+)\/([^/]+)$/);
      if (action && route.request().method() === "PATCH") {
        kitchen.actions.push(`${action[1].slice(0, 8)} ${action[2]}`);
        if (kitchen.onAction) return kitchen.onAction(route, action[1], action[2]);
        return route.fulfill({ status: 204 });
      }
      return route.fulfill({ json: [] });
    },
  );
  await page.goto("/");
  await expect(page.getByRole("heading", { name: "Panoul bucătăriei" })).toBeVisible();
  return kitchen;
}

const toggle = (page: Page, label: string) =>
  page.locator(".kitchen-order-toggle", { hasText: label });
const details = (page: Page, prefix: string) =>
  page.locator(`[id="kitchen-order-details-${prefix}-0000-0000-0000-000000000000"]`);
const filter = (page: Page, name: RegExp) =>
  page.getByRole("group", { name: "Filtrează după status" }).getByRole("button", { name });
const summaryValue = (page: Page, label: string) =>
  page.getByLabel("Sumar comenzi").locator("article", { hasText: label }).locator("strong");
const refreshButton = (page: Page) => page.getByRole("button", { name: "Actualizează acum" });

test("the summary counts orders, portions to prepare and pickups", async ({ page }) => {
  await openKitchen(page);

  await expect(summaryValue(page, "Comenzi în interval")).toHaveText("5");
  await expect(summaryValue(page, "De pregătit")).toHaveText("3");
  await expect(summaryValue(page, "Comenzi predate")).toHaveText("1");
  await expect(page.getByText(/^Ultima actualizare: /)).toBeVisible();
});

test("status filters show counts and only the matching orders", async ({ page }) => {
  await openKitchen(page);
  await expect(page.locator(".kitchen-order-row")).toHaveCount(5);
  await expect(
    page.getByRole("group", { name: "Filtrează după status" }).getByRole("button"),
  ).toHaveText([/Toate\s*5/, /Plasate\s*1/, /Gata\s*1/, /Ridicate\s*1/, /Neprezentate\s*1/, /Anulate\s*1/]);

  for (const [name, label, status] of [
    [/^Plasate/, "AAAAAAAA", "Plasată"],
    [/^Gata/, "BBBBBBBB", "Gata de ridicare"],
    [/^Ridicate/, "CCCCCCCC", "Ridicată"],
    [/^Neprezentate/, "DDDDDDDD", "Neprezentat"],
    [/^Anulate/, "EEEEEEEE", "Anulată"],
  ] as const) {
    await filter(page, name).click();
    await expect(filter(page, name)).toHaveAttribute("aria-pressed", "true");
    await expect(page.locator(".kitchen-order-row")).toHaveCount(1);
    await expect(page.locator(".kitchen-order-row")).toContainText(label);
    await expect(page.locator(".kitchen-status")).toHaveText(status);
  }
});

test("numeric statuses are displayed like named ones", async ({ page }) => {
  await openKitchen(page, {
    orders: [0, 1, 2, 3, 4].map((status) => order(`${status}`.repeat(8), status)),
  });

  await expect(page.locator(".kitchen-status")).toHaveText([
    "Plasată", "Anulată", "Ridicată", "Neprezentat", "Gata de ridicare",
  ]);
});

test("empty windows, empty intervals and empty filters are explained", async ({ page }) => {
  const kitchen = await openKitchen(page, { orders: [order("aaaaaaaa", "Placed")] });
  await filter(page, /^Anulate/).click();
  await expect(page.getByText("Nicio comandă cu acest status")).toBeVisible();

  kitchen.orders = [];
  await refreshButton(page).click();
  await expect(page.getByText("Nu sunt comenzi în acest interval")).toBeVisible();

  kitchen.windows = [];
  await page.getByLabel("Data").fill("2099-06-16");
  await expect(page.getByLabel("Interval de ridicare")).toBeDisabled();
  await expect(page.getByLabel("Interval de ridicare")).toHaveText("Nu există intervale");
  await expect(page.getByText("Alege un interval de ridicare")).toBeVisible();
  await expect(refreshButton(page)).toBeDisabled();
  expect(kitchen.windowDates.at(-1)).toBe("2099-06-16");
});

test("choosing another window loads its orders", async ({ page }) => {
  const kitchen = await openKitchen(page);
  await expect(page.locator(".kitchen-order-row")).toHaveCount(5);
  await expect(page.locator(".kitchen-orders-heading p")).toHaveText("12:00–12:15");
  kitchen.orders = [order("ffffffff", "Placed")];

  await page.getByLabel("Interval de ridicare").selectOption(secondWindow.startsAt);

  await expect(page.locator(".kitchen-order-row")).toHaveCount(1);
  await expect(toggle(page, "FFFFFFFF")).toBeVisible();
  await expect(page.locator(".kitchen-orders-heading p")).toHaveText("12:15–12:30");
  expect(kitchen.orderRequests.at(-1)).toBe(secondWindow.startsAt);
});

test("order details open from the button and the row and show ingredients and allergens", async ({ page }) => {
  await openKitchen(page);
  const button = toggle(page, "AAAAAAAA");
  await expect(button).toHaveAttribute("aria-expanded", "false");
  await expect(button).toContainText("Conține alergeni");
  await expect(toggle(page, "BBBBBBBB")).not.toContainText("Conține alergeni");

  await button.click();

  await expect(button).toHaveAttribute("aria-expanded", "true");
  await expect(details(page, "aaaaaaaa").getByRole("listitem")).toHaveText([
    /Supa\s*morcovi, telina\s*Alergeni: telina\s*× 2/,
    /Orez\s*Fără ingrediente listate\s*× 1/,
  ]);

  await page.locator(".kitchen-order-row", { hasText: "AAAAAAAA" }).locator(".kitchen-status").click();
  await expect(details(page, "aaaaaaaa")).toHaveCount(0);
});

test("each status offers only its allowed actions", async ({ page }) => {
  await openKitchen(page);

  for (const [prefix, actions] of [
    ["aaaaaaaa", ["Comandă gata", "Marchează neprezentat"]],
    ["bbbbbbbb", ["Marchează neprezentat"]],
    ["cccccccc", []],
    ["dddddddd", []],
    ["eeeeeeee", []],
  ] as const) {
    await toggle(page, prefix.toUpperCase()).click();
    await expect(details(page, prefix)).toBeVisible();
    await expect(details(page, prefix).getByRole("button")).toHaveText([...actions]);
  }
});

test("a successful action blocks its order while saving, then reloads and confirms", async ({ page }) => {
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  const kitchen = await openKitchen(page);
  kitchen.onAction = async (route) => {
    await held;
    kitchen.orders = [order("aaaaaaaa", "Ready"), ...kitchen.orders.slice(1)];
    return route.fulfill({ status: 204 });
  };
  await toggle(page, "AAAAAAAA").click();
  await toggle(page, "BBBBBBBB").click();

  await details(page, "aaaaaaaa").getByRole("button", { name: "Comandă gata" }).click();

  await expect(details(page, "aaaaaaaa").getByRole("button")).toHaveText([
    "Se salvează…", "Marchează neprezentat",
  ]);
  for (const button of await details(page, "aaaaaaaa").getByRole("button").all())
    await expect(button).toBeDisabled();
  await expect(
    details(page, "bbbbbbbb").getByRole("button", { name: "Marchează neprezentat" }),
  ).toBeEnabled();

  release();
  const text = "Comanda AAAAAAAA este gata de ridicare.";
  await expect(page.locator(".kitchen-feedback")).toContainText(text);
  await expect(details(page, "aaaaaaaa").getByText(text)).toBeVisible();
  await expect(
    page.locator(".kitchen-order-row", { hasText: "AAAAAAAA" }).locator(".kitchen-status"),
  ).toHaveText("Gata de ridicare");
  expect(kitchen.actions).toEqual(["aaaaaaaa ready"]);

  await page.getByRole("button", { name: "Închide mesajul" }).click();
  await expect(page.getByText(text)).toHaveCount(0);
});

test("orders updated at the same time stay blocked until their own request ends", async ({ page }) => {
  const release: Record<string, () => void> = {};
  await openKitchen(page, {
    onAction: async (route, orderId) => {
      await new Promise<void>((resolve) => (release[orderId.slice(0, 8)] = resolve));
      return route.fulfill({ status: 204 });
    },
  });
  await toggle(page, "AAAAAAAA").click();
  await toggle(page, "BBBBBBBB").click();
  const first = details(page, "aaaaaaaa").getByRole("button");
  const second = details(page, "bbbbbbbb").getByRole("button");

  await first.filter({ hasText: "Comandă gata" }).click();
  await second.filter({ hasText: "Marchează neprezentat" }).click();

  await expect(second).toHaveText(["Se salvează…"]);
  await expect(first).toHaveText(["Se salvează…", "Marchează neprezentat"]);
  for (const button of await first.all()) await expect(button).toBeDisabled();

  await expect.poll(() => Object.keys(release).sort()).toEqual(["aaaaaaaa", "bbbbbbbb"]);
  release.aaaaaaaa();
  await expect(first).toHaveText(["Comandă gata", "Marchează neprezentat"]);
  for (const button of await first.all()) await expect(button).toBeEnabled();
  await expect(second).toHaveText(["Se salvează…"]);
  await expect(second).toBeDisabled();

  release.bbbbbbbb();
  await expect(second).toHaveText(["Marchează neprezentat"]);
  await expect(second).toBeEnabled();
});

for (const [name, status, body, reason, reloads] of [
  ["an early no-show", 409, "An order can be marked as no-show only after the window.",
    "Poate fi marcată ca neprezentat doar după ce se termină intervalul de ridicare.", true],
  ["a changed order", 409, "Only a placed order can be updated.",
    "Statusul ei s-a schimbat între timp. Lista a fost actualizată.", true],
  ["a missing order", 404, "", "Comanda nu mai există.", true],
  ["a forbidden action", 403, "", "Contul tău nu are dreptul să modifice comenzi.", false],
  ["a server error", 500, "", "Serverul a întâmpinat o eroare. Încearcă din nou.", false],
] as const) {
  test(`${name} is refused with an explanation`, async ({ page }) => {
    const kitchen = await openKitchen(page, {
      onAction: (route) => route.fulfill({ status, json: body }),
    });
    await toggle(page, "AAAAAAAA").click();
    const before = kitchen.orderRequests.length;

    await details(page, "aaaaaaaa").getByRole("button", { name: "Marchează neprezentat" }).click();

    const text = `Comanda AAAAAAAA nu a putut fi marcată ca neprezentat. ${reason}`;
    await expect(page.locator(".kitchen-feedback").getByText(text)).toBeVisible();
    await expect(page.locator(".kitchen-feedback")).toHaveAttribute("role", "alert");
    await expect(details(page, "aaaaaaaa").getByText(text)).toBeVisible();
    await expect.poll(() => kitchen.orderRequests.length > before).toBe(reloads);
  });
}

test("refreshing keeps the filter, open rows and, after a failure, the last data", async ({ page }) => {
  const kitchen = await openKitchen(page);
  await filter(page, /^Plasate/).click();
  await toggle(page, "AAAAAAAA").click();
  kitchen.orders = [...kitchen.orders, order("ffffffff", "Placed")];

  await refreshButton(page).click();

  await expect(page.locator(".kitchen-order-row")).toHaveCount(2);
  await expect(filter(page, /^Plasate/)).toHaveAttribute("aria-pressed", "true");
  await expect(details(page, "aaaaaaaa")).toBeVisible();

  kitchen.failOrders = true;
  await refreshButton(page).click();

  await expect(page.getByRole("alert")).toHaveText(
    "Actualizarea automată a eșuat: Baza de date nu răspunde. Se afișează ultimele date primite.",
  );
  await expect(page.locator(".kitchen-order-row")).toHaveCount(2);
  await expect(details(page, "aaaaaaaa")).toBeVisible();

  // Filtering an open row away and back keeps it open.
  await filter(page, /^Anulate/).click();
  await expect(details(page, "aaaaaaaa")).toHaveCount(0);
  await filter(page, /^Toate/).click();
  await expect(details(page, "aaaaaaaa")).toBeVisible();
});

test("a failed first load shows the error and recovers", async ({ page }) => {
  const kitchen = await openKitchen(page, { failOrders: true });
  await expect(page.getByRole("alert")).toHaveText("Baza de date nu răspunde.");
  await expect(summaryValue(page, "Comenzi în interval")).toHaveText("0");

  kitchen.failOrders = false;
  await refreshButton(page).click();

  await expect(page.getByRole("alert")).toHaveCount(0);
  await expect(page.locator(".kitchen-order-row")).toHaveCount(5);
});

test("orders refresh automatically, but never while a request is running", async ({ page }) => {
  await page.clock.install();
  let release = () => {};
  const kitchen = await openKitchen(page);
  await expect(page.locator(".kitchen-order-row")).toHaveCount(5);
  const initial = kitchen.orderRequests.length;
  kitchen.beforeOrders = () => new Promise<void>((resolve) => (release = resolve));

  await page.clock.runFor(20_000);
  await expect.poll(() => kitchen.orderRequests.length).toBe(initial + 1);
  await expect(page.getByText("Se actualizează…")).toBeVisible();
  await expect(refreshButton(page)).toBeDisabled();
  await page.clock.runFor(40_000);
  expect(kitchen.orderRequests).toHaveLength(initial + 1);

  kitchen.beforeOrders = undefined;
  release();
  await expect(refreshButton(page)).toBeEnabled();
  await page.clock.runFor(20_000);
  await expect.poll(() => kitchen.orderRequests.length).toBe(initial + 2);
});

test("portions are sorted and long lists can be expanded", async ({ page }) => {
  await openKitchen(page, {
    items: Array.from({ length: 14 }, (_, index) => ({
      menuItemId: `dish-${index}`,
      name: `Preparat ${index + 1}`,
      portions: index + 1,
    })),
  });
  const portions = page.getByRole("region", { name: "Sumar porții pe preparat" });

  await expect(portions.locator("b")).toHaveCount(12);
  await expect(portions.locator("b").first()).toHaveText("14");
  await portions.getByRole("button", { name: "Arată toate cele 14 preparate" }).click();
  await expect(portions.locator("b")).toHaveCount(14);
  await portions.getByRole("button", { name: "Arată mai puține" }).click();
  await expect(portions.locator("b")).toHaveCount(12);
});

test("a pickup code is checked, then confirmed, and the orders reload", async ({ page }) => {
  const requests: string[] = [];
  const kitchen = await openKitchen(page);
  kitchen.onPickupCode = (route, step, code) => {
    requests.push(`${step} ${code}`);
    if (step === "confirm") kitchen.orders = [order("aaaaaaaa", "PickedUp")];
    return route.fulfill({
      json: {
        orderReference: "AAAAAAAA",
        pickupStartsAt: firstWindow.startsAt,
        pickupEndsAt: firstWindow.endsAt,
        status: "Ready",
        totalPrice: 25,
        items: [{ name: "Supa", quantity: 2 }],
      },
    });
  };
  const section = page.getByRole("region", { name: "Verifică ridicarea" });
  const input = section.getByLabel("Cod de ridicare");
  const verify = section.getByRole("button", { name: "Verifică" });
  await expect(page.locator(".kitchen-order-row")).toHaveCount(5);

  await input.pressSequentially("12a34");
  await expect(input).toHaveValue("1234");
  await expect(verify).toBeDisabled();
  await input.fill("123456789");
  await verify.click();

  await expect(section.getByText("Comanda AAAAAAAA · 12:00–12:15")).toBeVisible();
  await expect(section.getByRole("listitem")).toHaveText("Supa × 2");
  await expect(section.getByText(/^Total: 25,00/)).toBeVisible();
  await section.getByRole("button", { name: "Confirmă predarea" }).click();

  await expect(section.getByRole("status")).toHaveText(
    "Comanda a fost predată și codul a fost dezactivat.",
  );
  await expect(input).toHaveValue("");
  await expect(page.locator(".kitchen-order-row")).toHaveCount(1);
  expect(requests).toEqual(["verify 123456789", "confirm 123456789"]);
});

test("the pickup code cannot change while it is being checked", async ({ page }) => {
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  await openKitchen(page, {
    onPickupCode: async (route) => {
      await held;
      return route.fulfill({
        json: {
          orderReference: "AAAAAAAA",
          pickupStartsAt: firstWindow.startsAt,
          pickupEndsAt: firstWindow.endsAt,
          status: "Ready",
          totalPrice: 25,
          items: [{ name: "Supa", quantity: 2 }],
        },
      });
    },
  });
  const section = page.getByRole("region", { name: "Verifică ridicarea" });
  const input = section.getByLabel("Cod de ridicare");
  await input.fill("123456789");

  await section.getByRole("button", { name: "Verifică" }).click();

  // Otherwise the details of one order could be confirmed with the code of another.
  await expect(section.getByRole("button", { name: "Se verifică…" })).toBeVisible();
  await expect(input).toBeDisabled();

  release();
  await expect(section.getByText("Comanda AAAAAAAA")).toBeVisible();
  await expect(input).toBeEnabled();
  await expect(input).toHaveValue("123456789");
});

test("a refused pickup code shows the reason and cannot be confirmed", async ({ page }) => {
  await openKitchen(page, {
    onPickupCode: (route) =>
      route.fulfill({ status: 409, json: "Codul devine activ la începutul intervalului de ridicare." }),
  });
  const section = page.getByRole("region", { name: "Verifică ridicarea" });

  await section.getByLabel("Cod de ridicare").fill("123456789");
  await section.getByRole("button", { name: "Verifică" }).click();

  await expect(section.getByRole("alert")).toHaveText(
    "Codul devine activ la începutul intervalului de ridicare.",
  );
  await expect(section.getByRole("button", { name: "Confirmă predarea" })).toHaveCount(0);
});
