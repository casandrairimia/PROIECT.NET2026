import { test, expect, type Page } from "@playwright/test";

// These fixtures isolate the UI from stock, dates and accounts in a real database.
const dishes = Array.from({ length: 30 }, (_, index) => ({
  id: `dish-${index}`,
  title:
    index === 0
      ? "Supa de legume"
      : index === 1
        ? "Șnițel cu piure"
        : `Preparat ${index + 1}`,
  description:
    "Preparat proaspat, cu ingrediente de sezon si o descriere completa.",
  price: 12 + index,
  ingredients: ["cartofi", "morcovi"],
  allergens: index === 1 ? ["gluten", "oua"] : [],
  ...(index === 0 ? { imageUrl: "/broken-dish.jpg" } : {}),
}));
const menu = {
  id: "menu-1",
  date: "2099-06-15",
  orderCutoff: "10:00:00",
  isPublished: true,
  entries: dishes.map((dish, index) => ({
    id: `entry-${index}`,
    menuItemId: dish.id,
    availableStock: index === 2 ? 0 : index === 0 ? 2 : 10,
  })),
};

function catalogResponse(
  url: URL,
  overrides: Record<string, Partial<(typeof dishes)[number]>> = {},
) {
  const normalized = (value: string) =>
    value
      .normalize("NFD")
      .replace(/[\u0300-\u036f]/g, "")
      .toLowerCase()
      .trim();
  const search = normalized(url.searchParams.get("search") ?? "");
  const excluded = url.searchParams.getAll("excludeAllergen").map(normalized);
  const items = dishes
    .map((dish, index) => {
      const item = { ...dish, ...overrides[dish.id] };
      return {
        ...item,
        name: item.title,
        entryId: menu.entries[index].id,
        initialStock: menu.entries[index].availableStock,
        availableStock: menu.entries[index].availableStock,
      };
    })
    .filter(
      (item) =>
        normalized(item.name).includes(search) &&
        (url.searchParams.get("availableOnly") !== "true" ||
          item.availableStock > 0) &&
        !item.allergens.some((allergen) =>
          excluded.includes(normalized(allergen)),
        ),
    );
  const page = Number(url.searchParams.get("page") ?? 1);
  const pageSize = Number(url.searchParams.get("pageSize") ?? 20);
  return {
    items: items.slice((page - 1) * pageSize, page * pageSize),
    totalCount: items.length,
    page,
    pageSize,
    totalPages: Math.ceil(items.length / pageSize),
  };
}

async function prepareMenu(page: Page) {
  let saved = false;
  await page.addInitScript(() =>
    sessionStorage.setItem("campusCanteenAccessToken", "test.student.token"),
  );
  await page.route(
    (url) => url.pathname.startsWith("/api/"),
    async (route) => {
      const path = new URL(route.request().url()).pathname;
      if (path === "/api/v1/waitlist/mine")
        return route.fulfill({ json: { dailyMenuEntryIds: [] } });
      if (path === "/api/v1/student/favorites")
        return route.fulfill({ json: saved ? [dishes[0]] : [] });
      if (path === "/api/v1/student/favorites/dish-0") {
        saved = route.request().method() === "PUT";
        return route.fulfill({ status: 204 });
      }
      if (path === "/api/v1/daily-menus")
        return route.fulfill({ json: [menu] });
      if (path === "/api/v2/daily-menus/menu-1/items") {
        return route.fulfill({
          json: catalogResponse(new URL(route.request().url())),
        });
      }
      if (path.endsWith("/reviews")) {
        return route.fulfill({
          json: {
            items: [],
            averageRating: null,
            totalCount: 0,
            page: 1,
            pageSize: 5,
          },
        });
      }
      if (path === "/api/v1/reviews/mine")
        return route.fulfill({ json: { items: [] } });
      if (path.startsWith("/api/v1/menu-items/")) {
        return route.fulfill({
          json: dishes.find((dish) => path.endsWith(`/${dish.id}`)),
        });
      }
      if (path === "/api/pickup-windows")
        return route.fulfill({
          json: [
            {
              id: "window-1",
              startsAt: "2099-06-15T09:00:00Z",
              endsAt: "2099-06-15T09:15:00Z",
              availableSeats: 20,
              isAvailable: true,
            },
          ],
        });
      return route.fulfill({ json: { orderId: "order-123", pickupCode: null }, status: 201 });
    },
  );
  await page.goto("/");
  await expect(page.locator(".dish-card")).toHaveCount(9);
}

async function openCart(page: Page, mobile: boolean) {
  if (mobile) await page.getByRole("button", { name: /Vezi comanda/ }).click();
  return mobile
    ? page.getByRole("dialog", { name: /Comanda ta/ })
    : page.locator("#comanda");
}

test.beforeEach(async ({ page }) => {
  await prepareMenu(page);
});

test("pagination and combined filters preserve quantities in the cart", async ({
  page,
  isMobile,
}) => {
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  await page.getByRole("button", { name: "Inainte", exact: true }).click();
  await expect(page.getByText("Pagina 2 din 4")).toBeVisible();
  await page.getByRole("button", { name: "Inapoi", exact: true }).click();
  await expect(page.locator(".dish-selected-badge").first()).toHaveText(
    "1 in cos",
  );
  await page.getByLabel("Cauta un preparat").fill("snitel");
  await expect(page.locator(".dish-card")).toHaveCount(1);
  await page.getByLabel("Doar disponibile").check();
  await page.getByText("Exclude alergeni", { exact: true }).click();
  await page.getByLabel("gluten", { exact: true }).check();
  await expect(
    page.getByRole("heading", {
      name: "Niciun preparat nu corespunde filtrelor.",
    }),
  ).toBeVisible();
  await page.getByRole("button", { name: "Arata toate preparatele" }).click();
  await expect(page.locator(".dish-card")).toHaveCount(9);
  const cart = await openCart(page, isMobile);
  await expect(cart.locator(".order-line")).toHaveCount(1);
  await expect(cart.locator(".order-line")).toContainText("Supa de legume");
});

test("details expose ingredients, escape restores focus, broken images have a fallback", async ({
  page,
}) => {
  const trigger = page.getByRole("button", {
    name: "Vezi detalii pentru Supa de legume",
  });
  await trigger.click();
  const dialog = page.getByRole("dialog", { name: "Supa de legume" });
  await expect(
    dialog.getByText("cartofi, morcovi", { exact: true }),
  ).toBeVisible();
  await expect(dialog.getByLabel("Imagine indisponibila")).toBeVisible();
  await page.keyboard.press("Shift+Tab");
  expect(
    await dialog.evaluate((element) =>
      element.contains(document.activeElement),
    ),
  ).toBe(true);
  await page.keyboard.press("Escape");
  await expect(dialog).not.toBeVisible();
  await expect(trigger).toBeFocused();
});

test("sold out dishes cannot be ordered and quantities stop at available stock", async ({
  page,
}) => {
  const soldOutCard = page.locator(".dish-card").nth(2);
  await expect(soldOutCard).toContainText("Stoc epuizat");
  await expect(
    soldOutCard.getByRole("button", { name: /Adaugă .* în comandă/ }),
  ).toHaveCount(0);
  await expect(
    soldOutCard.getByRole("button", { name: "Anunță-mă când revine" }),
  ).toBeEnabled();
  const soldOut = page.locator(".dish-card").nth(2);
  await expect(soldOut.getByRole("button", { name: /Anunță-mă când revine/ })).toBeVisible();
  await expect(soldOut.getByRole("button", { name: /Adaugă Preparat/ })).toHaveCount(0);
  const card = page.locator(".dish-card").first();
  await card.getByRole("button", { name: /Adaugă Supa/ }).click();
  const increment = card.getByRole("button", { name: /Adaugă o porție/ });
  await increment.click();
  await expect(increment).toBeDisabled();
  await card.getByRole("button", { name: /Elimină o porție/ }).click();
  await expect(increment).toBeEnabled();
  await card.getByRole("button", { name: /Elimină o porție/ }).click();
  await expect(card.locator(".dish-selected-badge")).toHaveCount(0);
});

test("placing an order sends selected quantities and clears the cart on success", async ({
  page,
  isMobile,
}) => {
  let submitted: Record<string, unknown> | undefined;
  await page.route("**/api/v1/orders", async (route) => {
    submitted = route.request().postDataJSON();
    return route.fulfill({ status: 201, json: { orderId: "order-123", pickupCode: null } });
  });
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-message")).toContainText(
    "Comanda a fost plasată cu succes.",
  );
  expect(submitted?.lines).toEqual([
    { dailyMenuEntryId: "entry-0", quantity: 1 },
  ]);
  expect(submitted?.dailyMenuId).toBe("menu-1");
  await expect(cart.locator(".order-line")).toHaveCount(0);
});

test("a retried order reuses its idempotency key", async ({
  page,
  isMobile,
}) => {
  const keys: string[] = [];
  await page.route("**/api/v1/orders", async (route) => {
    keys.push(route.request().headers()["idempotency-key"]);
    if (keys.length === 1) return route.abort("failed");
    return route.fulfill({ status: 201, json: { orderId: `order-${keys.length}`, pickupCode: `12345678${keys.length}` } });
  });
  const soupCard = page.locator(".dish-card").first();
  await soupCard.getByRole("button", { name: /Adaugă Supa/ }).click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");

  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-line")).toHaveCount(1);
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-message")).toContainText("Cod de ridicare: 123456782.");

  expect(keys[0]).toMatch(/^[0-9a-f-]{36}$/);
  expect(keys[1]).toBe(keys[0]);
});

test("a changed order after a failed attempt gets a new idempotency key", async ({
  page,
  isMobile,
}) => {
  const keys: string[] = [];
  await page.route("**/api/v1/orders", async (route) => {
    keys.push(route.request().headers()["idempotency-key"]);
    if (keys.length === 1) return route.abort("failed");
    return route.fulfill({ status: 201, json: { orderId: "changed-order", pickupCode: "234567891" } });
  });
  const soupCard = page.locator(".dish-card").first();
  await soupCard.getByRole("button", { name: /Adaugă Supa/ }).click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");

  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-line")).toHaveCount(1);
  await cart.getByRole("button", { name: /Adaugă o porție/ }).first().click();
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-message")).toContainText("Cod de ridicare: 234567891.");

  expect(keys).toHaveLength(2);
  expect(keys[1]).not.toBe(keys[0]);
});

test("allergen confirmation is required and sends the confirmation token", async ({
  page,
  isMobile,
}) => {
  let attempts = 0;
  await page.route("**/api/v1/orders", async (route) => {
    attempts++;
    const body = route.request().postDataJSON();
    if (!body.allergenConfirmation)
      return route.fulfill({
        status: 409,
        json: {
          matches: { "Șnițel cu piure": ["gluten"] },
          confirmation: "confirmation-123",
        },
      });
    expect(body.allergenConfirmation).toBe("confirmation-123");
    return route.fulfill({ status: 201, json: { orderId: "confirmed-order", pickupCode: "345678912" } });
  });
  await page
    .locator(".dish-card")
    .nth(1)
    .getByRole("button", { name: /Adaugă Șnițel/ })
    .click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".allergen-warning")).toBeVisible();
  expect(attempts).toBe(1);
  await cart
    .getByRole("button", { name: "Confirmă și plasează comanda" })
    .click();
  await expect(cart.locator(".order-message")).toContainText("Cod de ridicare: 345678912.");
  expect(attempts).toBe(2);
});

test("large menus and long names fit the viewport in the single grid layout", async ({
  page,
}, testInfo) => {
  await page.route(
    (url) => url.pathname === "/api/v2/daily-menus/menu-1/items",
    (route) =>
      route.fulfill({
        json: catalogResponse(new URL(route.request().url()), {
          "dish-0": {
            title:
              "Preparat cu un nume foarte lung pentru verificarea afisarii pe ecrane mici si in meniuri mari",
          },
        }),
      }),
  );
  await page.reload();
  await expect(page.locator(".dish-card")).toHaveCount(9);
  await expect(page.locator(".dish-list-grid")).toBeVisible();
  await expect(
    page.getByRole("button", { name: "Afișare listă" }),
  ).toHaveCount(0);
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= window.innerWidth,
    ),
  ).toBe(true);
  await page.screenshot({
    path: testInfo.outputPath("menu-grid.png"),
    fullPage: true,
  });
});

test("a rejected order keeps quantities and displays the API error", async ({
  page,
  isMobile,
}) => {
  await page.route("**/api/v1/orders", (route) =>
    route.fulfill({
      status: 400,
      json: { message: "Termenul de comanda a expirat." },
    }),
  );
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-message")).toContainText(
    "Termenul de comanda a expirat.",
  );
  await expect(cart.locator(".order-line")).toHaveCount(1);
});

test("menu loading errors can be retried and empty menus have a clear state", async ({
  page,
}) => {
  await page.route("**/api/v1/daily-menus", (route) =>
    route.fulfill({ status: 500, body: "Server indisponibil" }),
  );
  await page.reload();
  await expect(page.getByRole("alert")).toContainText("Server indisponibil");
  await page.route("**/api/v1/daily-menus", (route) =>
    route.fulfill({ json: [] }),
  );
  await page.getByRole("button", { name: "Încearcă din nou" }).click();
  await expect(
    page.getByRole("heading", {
      name: "Nu există meniuri publicate momentan.",
    }),
  ).toBeVisible();
});

test("login signs in without an OTP step and keeps the cart", async ({
  page,
}) => {
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  await page.getByRole("button", { name: "Deconectare" }).click();
  await page.getByRole("button", { name: "Contul meu", exact: true }).click();
  const navigation = page.getByRole("navigation", {
    name: "Navigare principală",
  });
  expect(
    await navigation.evaluate((element) => {
      const bounds = element.getBoundingClientRect();
      return bounds.left >= 0 && bounds.right <= window.innerWidth;
    }),
  ).toBe(true);
  await page.route("**/api/v1/auth/login", (route) =>
    route.fulfill({
      json: { accessToken: "test.student.token" },
    }),
  );
  await page.getByLabel("Email instituțional").fill("student@student.uaic.ro");
  await page.getByLabel("Parolă", { exact: true }).fill("Example!12345");
  await page.getByRole("button", { name: /Intră în cont/ }).click();
  await expect(page.getByRole("button", { name: "Deconectare" })).toBeVisible();
  await expect(page.locator("#otp-code")).toHaveCount(0);
  await expect
    .poll(() => page.evaluate(() => sessionStorage.getItem("campusCanteenAccessToken")))
    .toBe("test.student.token");
  await expect(page.locator(".dish-selected-badge").first()).toHaveText(
    "1 in cos",
  );
});

test("forgot password sends a code and resets the password with it", async ({
  page,
}) => {
  const requests: { path: string; body: unknown }[] = [];
  await page.route("**/api/v1/auth/password/**", async (route) => {
    const path = new URL(route.request().url()).pathname;
    requests.push({ path, body: route.request().postDataJSON() });
    if (path.endsWith("/forgot"))
      return route.fulfill({
        json: { challengeId: "reset-1", expiresAt: "2099-01-01T00:00:00Z" },
      });
    return route.fulfill({ status: 204 });
  });
  await page.getByRole("button", { name: "Deconectare" }).click();
  await page.getByRole("button", { name: "Contul meu", exact: true }).click();

  await page.getByRole("button", { name: "Ai uitat parola?" }).click();
  await page.getByLabel("Email instituțional").fill("student@student.uaic.ro");
  await page.getByRole("button", { name: /Trimite codul/ }).click();

  await expect(
    page.getByRole("heading", { name: /Alege o parolă nouă/ }),
  ).toBeVisible();
  await expect(page.getByText("Cod trimis la student@student.uaic.ro.")).toBeVisible();
  await page.getByLabel("Cod de resetare").fill("123456");
  await page.getByLabel("Parolă nouă", { exact: true }).fill("Parola-noua-123!");
  await page.getByLabel("Confirmă parola nouă").fill("Alta-parola-123!");
  await page.getByRole("button", { name: /Schimbă parola/ }).click();
  await expect(page.getByText(/Parolele nu coincid/)).toBeVisible();
  expect(requests).toHaveLength(1);

  await page.getByLabel("Confirmă parola nouă").fill("Parola-noua-123!");
  await page.getByRole("button", { name: /Schimbă parola/ }).click();

  await expect(page.getByRole("heading", { name: /Bine ai revenit/ })).toBeVisible();
  await expect(page.getByText(/Parola a fost schimbată/)).toBeVisible();
  expect(requests).toEqual([
    {
      path: "/api/v1/auth/password/forgot",
      body: { email: "student@student.uaic.ro" },
    },
    {
      path: "/api/v1/auth/password/reset",
      body: { challengeId: "reset-1", code: "123456", newPassword: "Parola-noua-123!" },
    },
  ]);
});

test("an image provided by the catalog is displayed in the card and the details", async ({
  page,
}) => {
  await page.route("**/dish-picture.svg", (route) =>
    route.fulfill({
      contentType: "image/svg+xml",
      body: '<svg xmlns="http://www.w3.org/2000/svg" width="200" height="100"><rect width="200" height="100" fill="green"/></svg>',
    }),
  );
  await page.route(
    (url) => url.pathname === "/api/v2/daily-menus/menu-1/items",
    (route) =>
      route.fulfill({
        json: catalogResponse(new URL(route.request().url()), {
          "dish-0": { imageUrl: "/dish-picture.svg" },
        }),
      }),
  );
  await page.reload();
  const image = page
    .locator(".dish-card")
    .first()
    .getByRole("img", { name: "Supa de legume" });
  await expect(image).toBeVisible();
  await expect
    .poll(() =>
      image.evaluate((element: HTMLImageElement) => element.naturalWidth),
    )
    .toBeGreaterThan(0);
  await page
    .getByRole("button", { name: "Vezi detalii pentru Supa de legume" })
    .click();
  await expect(
    page.getByRole("dialog").getByRole("img", { name: "Supa de legume" }),
  ).toBeVisible();
});

test("catalog requests carry server pagination and filters without fetching each dish", async ({
  page,
}) => {
  const urls: URL[] = [];
  page.on("request", (request) => {
    if (new URL(request.url()).pathname.startsWith("/api/"))
      urls.push(new URL(request.url()));
  });
  await page.reload();
  await expect(page.locator(".dish-card")).toHaveCount(9);
  await page.getByRole("button", { name: "Inainte", exact: true }).click();
  await expect(page.locator(".dish-title-button").first()).toHaveText(
    "Preparat 10",
  );
  await page.getByLabel("Cauta un preparat").fill("snitel");
  await expect(page.locator(".dish-card")).toHaveCount(1);
  await page.getByLabel("Doar disponibile").check();
  await expect
    .poll(() =>
      urls.some(
        (url) =>
          url.searchParams.get("search") === "snitel" &&
          url.searchParams.get("availableOnly") === "true",
      ),
    )
    .toBe(true);
  const catalogUrls = urls.filter((url) => url.pathname.startsWith("/api/v2/"));
  expect(
    catalogUrls.some(
      (url) =>
        url.searchParams.get("page") === "2" &&
        url.searchParams.get("pageSize") === "9",
    ),
  ).toBe(true);
  expect(
    catalogUrls
      .filter((url) => url.searchParams.has("search"))
      .every((url) => url.searchParams.get("page") === "1"),
  ).toBe(true);
  expect(
    urls.filter((url) => url.pathname.startsWith("/api/v1/menu-items/")),
  ).toHaveLength(0);
});

test("a delayed search response cannot replace newer search results", async ({
  page,
}) => {
  let releaseOldResponse: (() => void) | undefined;
  await page.route(
    (url) => url.pathname === "/api/v2/daily-menus/menu-1/items",
    async (route) => {
      const url = new URL(route.request().url());
      if (url.searchParams.get("search") === "supa")
        await new Promise<void>((resolve) => {
          releaseOldResponse = resolve;
        });
      await route.fulfill({ json: catalogResponse(url) });
    },
  );
  await page.getByLabel("Cauta un preparat").fill("supa");
  await expect.poll(() => !!releaseOldResponse).toBe(true);
  await page.getByLabel("Cauta un preparat").fill("snitel");
  await expect(page.locator(".dish-title-button")).toHaveText([
    "Șnițel cu piure",
  ]);
  releaseOldResponse?.();
  await expect(page.locator(".dish-title-button")).toHaveText([
    "Șnițel cu piure",
  ]);
});

test("an allergen can be excluded even when no current card contains it", async ({
  page,
}) => {
  const requests: URL[] = [];
  page.on("request", (request) => requests.push(new URL(request.url())));
  await page.getByText("Exclude alergeni", { exact: true }).click();
  await page.getByLabel("Adauga un alergen de exclus").fill(" mustar ");
  await page.getByRole("button", { name: "Exclude", exact: true }).click();
  await expect(page.getByLabel("mustar", { exact: true })).toBeChecked();
  await expect
    .poll(() =>
      requests.some((url) =>
        url.searchParams.getAll("excludeAllergen").includes("mustar"),
      ),
    )
    .toBe(true);
});

test("reordering includes dishes outside the visible catalog page", async ({
  page,
  isMobile,
}) => {
  await page.route("**/api/v1/orders/mine?**", (route) =>
    route.fulfill({
      json: {
        orders: [
          {
            orderId: "old-order",
            menuDate: menu.date,
            status: "PickedUp",
            totalPrice: 82,
            lines: [
              {
                dailyMenuEntryId: "old-entry",
                quantity: 2,
                unitPrice: 41,
                menuItemName: "Preparat 30",
              },
            ],
          },
        ],
      },
    }),
  );
  await page.route("**/api/v1/orders/old-order/reorder-preview", (route) =>
    route.fulfill({
      json: {
        dailyMenuId: menu.id,
        lines: [
          {
            dailyMenuEntryId: "entry-29",
            menuItemId: "dish-29",
            menuItemName: "Preparat 30",
            quantity: 2,
          },
        ],
        unavailableItems: [],
      },
    }),
  );
  await page.getByRole("button", { name: "Istoricul comenzilor" }).click();
  await page.getByRole("button", { name: "Comandă din nou" }).click();
  const cart = await openCart(page, isMobile);
  await expect(cart.locator(".order-line")).toContainText("Preparat 30");
  await expect(cart.locator(".order-line")).toContainText("2 ×");
});

test("catalog entry IDs allow placing an order without looking up menu entries", async ({
  page,
  isMobile,
}) => {
  await page.route("**/api/v1/daily-menus", (route) =>
    route.fulfill({ json: [{ ...menu, entries: [] }] }),
  );
  let submitted: Record<string, unknown> | undefined;
  await page.route("**/api/v1/orders", async (route) => {
    submitted = route.request().postDataJSON();
    await route.fulfill({ status: 201, json: { orderId: "catalog-order", pickupCode: "456789123" } });
  });
  await page.reload();
  await expect(page.locator(".dish-card")).toHaveCount(9);
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-message")).toContainText("Cod de ridicare: 456789123.");
  expect(submitted?.lines).toEqual([
    { dailyMenuEntryId: "entry-0", quantity: 1 },
  ]);
});

test("favorite dishes survive reload and can be removed", async ({ page }) => {
  const heart = page.getByRole("button", { name: "Favorit: Supa de legume" });
  await heart.click();
  await expect(heart).toHaveAttribute("aria-pressed", "true");
  await page.reload();
  await expect(heart).toHaveAttribute("aria-pressed", "true");
  await page.getByRole("button", { name: /Favorite \(1\)/ }).click();
  await page.getByRole("button", { name: "Elimină Supa de legume din favorite" }).click();
  await expect(heart).toHaveAttribute("aria-pressed", "false");
});

test("profile shares favorites with menu before a profile is created", async ({ page }) => {
  await page.route("**/api/v1/student/profile", route => route.fulfill({ status: 404 }));
  const heart = page.getByRole("button", { name: "Favorit: Supa de legume" });
  await heart.click();
  await expect(heart).toHaveAttribute("aria-pressed", "true");
  await page.getByRole("button", { name: "Profil și preferințe" }).click();
  const panel = page.getByRole("region", { name: "Preparate favorite (1)" });
  await expect(panel).toBeVisible();
  await panel.getByRole("button", { name: "Elimină Supa de legume din favorite" }).click();
  await expect(page.getByText(/Apasă pe inima unui preparat din meniu/)).toBeVisible();
  await page.getByRole("button", { name: "Meniu", exact: true }).click();
  await expect(heart).toHaveAttribute("aria-pressed", "false");
});
