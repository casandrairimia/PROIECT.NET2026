import { test, expect, type Page, type Route } from "@playwright/test";

const menuItem = {
  id: "soup",
  entryId: "entry-soup",
  name: "Supa de legume",
  description: "Supa proaspata.",
  price: 12,
  ingredients: ["morcovi"],
  allergens: [],
  imageUrl: null,
  initialStock: 5,
  availableStock: 5,
};

const order = (orderId: string, status: string) => ({
  orderId,
  menuDate: "2099-06-15",
  status,
  totalPrice: 12,
  lines: [
    {
      dailyMenuEntryId: "entry-soup",
      quantity: 1,
      unitPrice: 12,
      menuItemName: "Supa de legume",
      menuItemId: "soup",
    },
  ],
});

const review = (id: number, rating: number, comment: string | null) => ({
  id: `review-${id}`,
  menuItemId: "soup",
  rating,
  comment,
  createdAt: "2099-06-15T12:00:00Z",
});

type Handler = (route: Route) => Promise<void>;

async function openApp(
  page: Page,
  options: { orders?: unknown[]; mine?: Handler; reviews?: Handler } = {},
) {
  await page.addInitScript(() =>
    sessionStorage.setItem("campusCanteenAccessToken", "test.student.token"),
  );
  await page.route(
    (url) => url.pathname.startsWith("/api/"),
    (route) => {
      const path = new URL(route.request().url()).pathname;
      if (path === "/api/v1/daily-menus")
        return route.fulfill({
          json: [
            {
              id: "menu-1",
              date: "2099-06-15",
              orderCutoff: "10:00:00",
              isPublished: true,
              entries: [
                { id: "entry-soup", menuItemId: "soup", availableStock: 5 },
              ],
            },
          ],
        });
      if (path === "/api/v2/daily-menus/menu-1/items")
        return route.fulfill({
          json: {
            items: [menuItem],
            totalCount: 1,
            page: 1,
            pageSize: 9,
            totalPages: 1,
          },
        });
      if (path === "/api/v1/orders/mine")
        return route.fulfill({ json: { orders: options.orders ?? [] } });
      if (path === "/api/v1/reviews/mine")
        return options.mine
          ? options.mine(route)
          : route.fulfill({ json: { items: [] } });
      if (path === "/api/v1/menu-items/soup/reviews" && options.reviews)
        return options.reviews(route);
      return route.fulfill({ json: [] });
    },
  );
  await page.goto("/");
  await expect(page.locator(".dish-card")).toHaveCount(1);
}

async function openHistory(page: Page) {
  await page.getByRole("button", { name: "Istoricul comenzilor" }).click();
  await expect(page.locator(".history-card").first()).toBeVisible();
}

const rateButton = (page: Page) =>
  page.getByRole("button", { name: "Evaluează Supa de legume" });

test("a picked-up dish can be reviewed once, in every order that contains it", async ({
  page,
}) => {
  let body: unknown;
  await openApp(page, {
    orders: [order("first", "PickedUp"), order("second", "PickedUp")],
    reviews: (route) => {
      body = route.request().postDataJSON();
      return route.fulfill({ status: 201, json: review(1, 4, "Foarte bună") });
    },
  });
  await openHistory(page);

  await expect(rateButton(page)).toHaveCount(2);
  await rateButton(page).first().click();
  await page.getByRole("radio", { name: "4 din 5" }).check();
  await page.getByLabel("Comentariu (opțional)").fill("  Foarte bună ");
  await page.getByRole("button", { name: "Trimite review-ul" }).click();

  await expect(page.getByText("Ai evaluat acest preparat")).toHaveCount(2);
  await expect(
    page.getByRole("img", { name: "Nota 4 din 5" }).first(),
  ).toBeVisible();
  await expect(rateButton(page)).toHaveCount(0);
  expect(body).toEqual({ rating: 4, comment: "Foarte bună" });
});

test("only picked-up orders offer the review form", async ({ page }) => {
  await openApp(page, {
    orders: ["Placed", "Ready", "Cancelled", "NoShow", "PickedUp"].map(
      (status) => order(status, status),
    ),
  });
  await openHistory(page);

  await expect(page.locator(".history-card")).toHaveCount(5);
  await expect(rateButton(page)).toHaveCount(1);
  await expect(
    page.locator("#order-PickedUp").getByRole("button", {
      name: "Evaluează Supa de legume",
    }),
  ).toBeVisible();
});

test("a rating is required and the comment is limited to 500 characters", async ({
  page,
}) => {
  let requests = 0;
  await openApp(page, {
    orders: [order("first", "PickedUp")],
    reviews: (route) => {
      requests++;
      return route.fulfill({ status: 201, json: review(1, 5, null) });
    },
  });
  await openHistory(page);
  await rateButton(page).click();

  await page.getByRole("button", { name: "Trimite review-ul" }).click();

  await expect(page.getByRole("alert")).toHaveText("Alege o notă de la 1 la 5.");
  expect(requests).toBe(0);
  await expect(page.getByLabel("Comentariu (opțional)")).toHaveAttribute(
    "maxlength",
    "500",
  );
});

test("a failed submission shows the error and keeps what was written", async ({
  page,
}) => {
  await openApp(page, {
    orders: [order("first", "PickedUp")],
    reviews: (route) => route.fulfill({ status: 500, body: "" }),
  });
  await openHistory(page);
  await rateButton(page).click();
  await page.getByRole("radio", { name: "3 din 5" }).check();
  await page.getByLabel("Comentariu (opțional)").fill("Prea sărat");

  await page.getByRole("button", { name: "Trimite review-ul" }).click();

  await expect(page.getByRole("alert")).toBeVisible();
  await expect(page.getByLabel("Comentariu (opțional)")).toHaveValue("Prea sărat");
  await expect(page.getByRole("radio", { name: "3 din 5" })).toBeChecked();
});

test("a dish already reviewed in another tab shows the stored review", async ({
  page,
}) => {
  let reviewed = false;
  await openApp(page, {
    orders: [order("first", "PickedUp")],
    mine: (route) =>
      route.fulfill({ json: { items: reviewed ? [review(1, 2, "Rece")] : [] } }),
    reviews: (route) => {
      reviewed = true;
      return route.fulfill({ status: 409, json: "Ai evaluat deja acest preparat." });
    },
  });
  await openHistory(page);
  await rateButton(page).click();
  await page.getByRole("radio", { name: "5 din 5" }).check();

  await page.getByRole("button", { name: "Trimite review-ul" }).click();

  await expect(page.getByRole("img", { name: "Nota 2 din 5" })).toBeVisible();
  await expect(page.getByText("Rece", { exact: true })).toBeVisible();
  await expect(rateButton(page)).toHaveCount(0);
});

test("failing to load own reviews hides the form until a retry succeeds", async ({
  page,
}) => {
  let available = false;
  await openApp(page, {
    orders: [order("first", "PickedUp")],
    mine: (route) =>
      available
        ? route.fulfill({ json: { items: [] } })
        : route.fulfill({ status: 500, body: "" }),
  });
  await openHistory(page);
  await expect(page.getByRole("alert")).toHaveText(
    "Review-urile tale nu au putut fi încărcate.",
  );
  await expect(rateButton(page)).toHaveCount(0);

  available = true;
  await page.getByRole("button", { name: "Reîncarcă review-urile" }).click();

  await expect(rateButton(page)).toBeVisible();
});

test("another student signing in never sees the previous student's reviews", async ({
  page,
}) => {
  let release = () => {};
  const held = new Promise<void>((resolve) => (release = resolve));
  let secondRequested = false;
  await openApp(page, {
    orders: [order("first", "PickedUp")],
    mine: async (route) => {
      if (route.request().headers().authorization === "Bearer test.student.token")
        return route.fulfill({ json: { items: [review(1, 2, "Comentariu privat")] } });
      secondRequested = true;
      await held;
      return route.fulfill({ json: { items: [] } });
    },
  });
  await page.route("**/api/v1/auth/login", (route) =>
    route.fulfill({ json: { accessToken: "second.student.token" } }),
  );
  await openHistory(page);
  await expect(page.getByText("Comentariu privat")).toBeVisible();

  await page.getByRole("button", { name: "Deconectare" }).click();
  await page.getByRole("button", { name: "Contul meu" }).click();
  await page.locator("#email").fill("second@student.test");
  await page.locator("#password").fill("Parola-Test-123!");
  await page.locator(".auth-form button[type=submit]").click();
  await openHistory(page);

  // The second student's reviews are still loading here.
  await expect.poll(() => secondRequested).toBe(true);
  await expect(page.getByText("Comentariu privat")).toHaveCount(0);
  await expect(page.getByText("Ai evaluat acest preparat")).toHaveCount(0);

  release();
  await expect(rateButton(page)).toBeVisible();
});

test("dish details show the average and load further reviews", async ({
  page,
}) => {
  const reviews = Array.from({ length: 6 }, (_, index) =>
    review(index, index === 0 ? 5 : 4, `Comentariul ${index + 1}`),
  );
  await openApp(page, {
    reviews: (route) => {
      const current = Number(
        new URL(route.request().url()).searchParams.get("page"),
      );
      return route.fulfill({
        json: {
          items: reviews.slice((current - 1) * 5, current * 5),
          averageRating: 25 / 6,
          totalCount: 6,
          page: current,
          pageSize: 5,
        },
      });
    },
  });
  await page.getByRole("button", { name: "Vezi detalii pentru Supa de legume" }).click();
  const section = page.getByRole("region", { name: "Review-uri" });

  await expect(section.getByText("4,2 din 5 · 6 review-uri")).toBeVisible();
  await expect(section.getByRole("listitem")).toHaveCount(5);
  await section.getByRole("button", { name: "Vezi mai multe review-uri" }).click();

  await expect(section.getByRole("listitem")).toHaveCount(6);
  await expect(section.getByText("Comentariul 6")).toBeVisible();
  await expect(
    section.getByRole("button", { name: "Vezi mai multe review-uri" }),
  ).toHaveCount(0);
});

test("dish details explain missing reviews and recover from an error", async ({
  page,
}) => {
  let available = false;
  await openApp(page, {
    reviews: (route) =>
      available
        ? route.fulfill({
            json: {
              items: [],
              averageRating: null,
              totalCount: 0,
              page: 1,
              pageSize: 5,
            },
          })
        : route.fulfill({ status: 500, body: "" }),
  });
  await page.getByRole("button", { name: "Vezi detalii pentru Supa de legume" }).click();
  const section = page.getByRole("region", { name: "Review-uri" });
  await expect(section.getByRole("alert")).toBeVisible();

  available = true;
  await section.getByRole("button", { name: "Încearcă din nou" }).click();

  await expect(
    section.getByText("Acest preparat nu are încă review-uri."),
  ).toBeVisible();
});
