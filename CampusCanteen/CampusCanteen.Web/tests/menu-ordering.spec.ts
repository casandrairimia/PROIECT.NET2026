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

async function prepareMenu(page: Page) {
  await page.addInitScript(() =>
    sessionStorage.setItem("campusCanteenAccessToken", "test.student.token"),
  );
  await page.route(
    (url) => url.pathname.startsWith("/api/"),
    async (route) => {
      const path = new URL(route.request().url()).pathname;
      if (path === "/api/v1/daily-menus")
        return route.fulfill({ json: [menu] });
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
      return route.fulfill({ json: { orderId: "order-123" }, status: 201 });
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
  await expect(
    page
      .locator(".dish-card")
      .nth(2)
      .getByRole("button", { name: /Adaugă Preparat/ }),
  ).toBeDisabled();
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
    return route.fulfill({ status: 201, json: { orderId: "order-123" } });
  });
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  const cart = await openCart(page, isMobile);
  await cart.getByLabel("Ora ridicării").selectOption("window-1");
  await cart.getByRole("button", { name: "Plasează comanda" }).click();
  await expect(cart.locator(".order-message")).toContainText("order-123");
  expect(submitted?.lines).toEqual([
    { dailyMenuEntryId: "entry-0", quantity: 1 },
  ]);
  expect(submitted?.dailyMenuId).toBe("menu-1");
  await expect(cart.locator(".order-line")).toHaveCount(0);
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
    return route.fulfill({ status: 201, json: { orderId: "confirmed-order" } });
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
  await expect(cart.locator(".order-message")).toContainText("confirmed-order");
  expect(attempts).toBe(2);
});

test("large menus and long names fit the viewport in grid and list views", async ({
  page,
}, testInfo) => {
  await page.route("**/api/v1/menu-items/dish-0", (route) =>
    route.fulfill({
      json: {
        ...dishes[0],
        title:
          "Preparat cu un nume foarte lung pentru verificarea afisarii pe ecrane mici si in meniuri mari",
      },
    }),
  );
  await page.reload();
  await expect(page.locator(".dish-card")).toHaveCount(9);
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= window.innerWidth,
    ),
  ).toBe(true);
  await page.screenshot({
    path: testInfo.outputPath("menu-grid.png"),
    fullPage: true,
  });
  await page.getByRole("button", { name: "Afișare listă" }).click();
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth <= window.innerWidth,
    ),
  ).toBe(true);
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

test("login still requires OTP and returning to the menu preserves the cart", async ({
  page,
}) => {
  await page
    .locator(".dish-card")
    .first()
    .getByRole("button", { name: /Adaugă Supa/ })
    .click();
  await page.getByRole("button", { name: "Deconectare" }).click();
  await page.getByRole("button", { name: "Contul meu", exact: true }).click();
  await page.route("**/api/v1/auth/login", (route) =>
    route.fulfill({
      json: {
        challengeId: "challenge-1",
        expiresAt: "2099-01-01T00:00:00Z",
      },
    }),
  );
  await page.getByLabel("Email instituțional").fill("student@student.uaic.ro");
  await page.getByLabel("Parolă", { exact: true }).fill("Example!12345");
  await page.getByRole("button", { name: /Intră în cont/ }).click();
  await expect(
    page.getByRole("heading", { name: /Confirmă autentificarea/ }),
  ).toBeVisible();
  await page.getByRole("link", { name: "Cantina Campus", exact: true }).click();
  await expect(page.locator(".dish-selected-badge").first()).toHaveText(
    "1 in cos",
  );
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
  await page.route("**/api/v1/menu-items/dish-0", (route) =>
    route.fulfill({
      json: { ...dishes[0], imageUrl: "/dish-picture.svg" },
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
