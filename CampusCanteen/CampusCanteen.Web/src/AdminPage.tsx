import { useCallback, useEffect, useMemo, useState, type FormEvent } from "react";
import {
  createDailyMenu,
  createMenuItem,
  getAdminMenuItem,
  deleteMenuItem,
  getAdminDailyMenus,
  getAdminMenuItems,
  publishDailyMenu,
  updateDailyMenu,
  updateMenuItem,
  type AdminDailyMenu,
  type AdminMenuItem,
} from "./api/admin";
import { ActionButton, EmptyState, FeedbackMessage, FormField, LoadingState } from "./components/Ui";

type AdminPageProps = { accessToken: string };

type DishForm = {
  title: string;
  description: string;
  price: string;
  ingredients: string;
  allergens: string;
  imageUrl: string;
};

type MenuEntryDraft = { menuItemId: string; initialStock: number };

const emptyDishForm: DishForm = {
  title: "",
  description: "",
  price: "",
  ingredients: "",
  allergens: "",
  imageUrl: "",
};

function parseList(value: string): string[] {
  return value.split(",").map((part) => part.trim()).filter(Boolean);
}

function localDateValue(): string {
  const now = new Date();
  const local = new Date(now.getTime() - now.getTimezoneOffset() * 60_000);
  return local.toISOString().slice(0, 10);
}

function getErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : "A apărut o eroare neașteptată.";
}

export default function AdminPage({ accessToken }: AdminPageProps) {
  const [menuItems, setMenuItems] = useState<AdminMenuItem[]>([]);
  const [dailyMenus, setDailyMenus] = useState<AdminDailyMenu[]>([]);
  const [selectedMenuId, setSelectedMenuId] = useState("");
  const [entryDrafts, setEntryDrafts] = useState<MenuEntryDraft[]>([]);
  const [dishForm, setDishForm] = useState<DishForm>(emptyDishForm);
  const [editingItem, setEditingItem] = useState<AdminMenuItem | null>(null);
  const [menuDate, setMenuDate] = useState(localDateValue);
  const [orderCutoff, setOrderCutoff] = useState("10:00");
  const [newEntryItemId, setNewEntryItemId] = useState("");
  const [newEntryStock, setNewEntryStock] = useState("10");
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState("");
  const [feedback, setFeedback] = useState("");

  const selectedMenu = useMemo(
    () => dailyMenus.find((menu) => menu.id === selectedMenuId) ?? null,
    [dailyMenus, selectedMenuId],
  );

  const loadData = useCallback(async (showLoading = true) => {
    if (showLoading) setIsLoading(true);
    setError("");
    try {
      const [items, menus] = await Promise.all([
        getAdminMenuItems(accessToken),
        getAdminDailyMenus(accessToken),
      ]);
      setMenuItems(items);
      setDailyMenus(menus);
      setSelectedMenuId((current) => current || menus[0]?.id || "");
    } catch (reason) {
      setError(getErrorMessage(reason));
    } finally {
      if (showLoading) setIsLoading(false);
    }
  }, [accessToken]);

  useEffect(() => {
    void loadData();
  }, [loadData]);

  useEffect(() => {
    setEntryDrafts(
      selectedMenu?.entries.map(({ menuItemId, initialStock }) => ({ menuItemId, initialStock })) ?? [],
    );
  }, [selectedMenu]);

  async function runAction(action: () => Promise<unknown>, successMessage: string) {
    setIsSaving(true);
    setError("");
    setFeedback("");
    try {
      await action();
      await loadData(false);
      setFeedback(successMessage);
    } catch (reason) {
      setError(getErrorMessage(reason));
    } finally {
      setIsSaving(false);
    }
  }

  async function handleDishSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const price = Number(dishForm.price);
    if (!Number.isFinite(price) || price <= 0) {
      setError("Introdu un preț mai mare decât zero.");
      return;
    }

    if (editingItem) {
      await runAction(
        () => updateMenuItem(accessToken, editingItem.id, {
          name: dishForm.title.trim(),
          description: dishForm.description.trim(),
          price,
          imageUrl: dishForm.imageUrl.trim() || null,
        }),
        "Preparatul a fost actualizat.",
      );
    } else {
      await runAction(
        () => createMenuItem(accessToken, {
          title: dishForm.title.trim(),
          description: dishForm.description.trim(),
          price,
          ingredients: parseList(dishForm.ingredients),
          allergens: parseList(dishForm.allergens),
          imageUrl: dishForm.imageUrl.trim() || null,
        }),
        "Preparatul a fost adăugat.",
      );
    }
    setDishForm(emptyDishForm);
    setEditingItem(null);
  }

  async function startEditing(item: AdminMenuItem) {
    setError("");
    setFeedback("");
    setIsSaving(true);
    try {
      const details = await getAdminMenuItem(accessToken, item.id);
      setEditingItem(item);
      setDishForm({
        title: details.title,
        description: details.description,
        price: String(details.price),
        ingredients: details.ingredients.join(", "),
        allergens: details.allergens.join(", "),
        imageUrl: details.imageUrl ?? "",
      });
    } catch (reason) {
      setError(getErrorMessage(reason));
    } finally {
      setIsSaving(false);
    }
  }

  function cancelEditing() {
    setEditingItem(null);
    setDishForm(emptyDishForm);
    setError("");
  }

  async function handleCreateMenu(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await runAction(async () => {
      const created = await createDailyMenu(accessToken, {
        date: menuDate,
        orderCutoff: `${orderCutoff}:00`,
      });
      setSelectedMenuId(created.id);
      setMenuDate(localDateValue());
    }, "Meniul zilnic a fost creat ca ciornă.");
  }

  function addEntry() {
    const stock = Number(newEntryStock);
    if (!selectedMenu || !newEntryItemId || !Number.isInteger(stock) || stock < 0) {
      setError("Alege un preparat și un stoc valid.");
      return;
    }
    if (entryDrafts.some((entry) => entry.menuItemId === newEntryItemId)) {
      setError("Preparatul este deja în acest meniu.");
      return;
    }
    setEntryDrafts((entries) => [...entries, { menuItemId: newEntryItemId, initialStock: stock }]);
    setNewEntryItemId("");
    setError("");
  }

  async function saveMenuEntries() {
    if (!selectedMenu) return;
    await runAction(
      () => updateDailyMenu(accessToken, selectedMenu.id, {
        date: selectedMenu.date,
        orderCutoff: selectedMenu.orderCutoff,
        entries: entryDrafts,
      }),
      "Preparatele și stocurile meniului au fost salvate.",
    );
  }

  async function handlePublish() {
    if (!selectedMenu) return;
    await runAction(
      () => publishDailyMenu(accessToken, selectedMenu.id),
      "Meniul a fost publicat.",
    );
  }

  async function handleDeleteItem(item: AdminMenuItem) {
    const confirmed = window.confirm(`Sigur vrei să ștergi preparatul „${item.name}”?`);
    if (!confirmed) return;

    await runAction(
      () => deleteMenuItem(accessToken, item.id),
      "Preparatul a fost șters.",
    );
  }

  return (
    <main className="admin-page">
      <header className="admin-page__header">
        <p className="admin-page__eyebrow">ADMINISTRARE CANTINĂ</p>
        <h1>Panou de administrare<span>.</span></h1>
        <p>Gestionează preparatele și meniurile publicate pentru studenți.</p>
      </header>

      {error && <FeedbackMessage className="admin-feedback" kind="error">{error}</FeedbackMessage>}
      {feedback && <FeedbackMessage className="admin-feedback" kind="success">{feedback}</FeedbackMessage>}

      {isLoading ? (
        <LoadingState>Se încarcă preparatele și meniurile…</LoadingState>
      ) : error && menuItems.length === 0 && dailyMenus.length === 0 ? (
        <div className="admin-retry-row">
          <ActionButton appearance="secondary" disabled={isSaving} onClick={() => void loadData()} type="button">
            Încearcă din nou
          </ActionButton>
        </div>
      ) : (
        <div className="admin-sections">
          <section aria-labelledby="admin-dishes-heading" className="admin-section">
            <div className="admin-section__heading">
              <div><p className="admin-page__eyebrow">CATALOG</p><h2 id="admin-dishes-heading">Preparate</h2></div>
              <span>{menuItems.length} în catalog</span>
            </div>

            <form className="admin-form" onSubmit={(event) => void handleDishSubmit(event)}>
              <h3>{editingItem ? "Editează preparatul" : "Adaugă un preparat"}</h3>
              <div className="admin-form__grid">
                <FormField id="admin-dish-name" label="Nume">
                  <input id="admin-dish-name" required maxLength={120} value={dishForm.title} onChange={(event) => setDishForm({ ...dishForm, title: event.target.value })} />
                </FormField>
                <FormField id="admin-dish-price" label="Preț (RON)">
                  <input id="admin-dish-price" required min="0.01" step="0.01" type="number" value={dishForm.price} onChange={(event) => setDishForm({ ...dishForm, price: event.target.value })} />
                </FormField>
                <FormField id="admin-dish-description" label="Descriere" className="admin-form__wide">
                  <input id="admin-dish-description" required maxLength={500} value={dishForm.description} onChange={(event) => setDishForm({ ...dishForm, description: event.target.value })} />
                </FormField>
                <FormField id="admin-dish-image" label="URL imagine (opțional)" className="admin-form__wide">
                  <input id="admin-dish-image" type="url" value={dishForm.imageUrl} onChange={(event) => setDishForm({ ...dishForm, imageUrl: event.target.value })} placeholder="https://…" />
                </FormField>
                {editingItem ? (
                  <>
                    <FormField
                      id="admin-dish-ingredients"
                      label="Ingrediente, separate prin virgulă"
                      hint="Ingredientele sunt doar pentru vizualizare; API-ul actual nu permite modificarea lor."
                    >
                      <input id="admin-dish-ingredients" readOnly value={dishForm.ingredients} />
                    </FormField>
                    <FormField
                      id="admin-dish-allergens"
                      label="Alergeni, separați prin virgulă"
                      hint="Alergenii sunt doar pentru vizualizare; API-ul actual nu permite modificarea lor."
                    >
                      <input id="admin-dish-allergens" readOnly value={dishForm.allergens} />
                    </FormField>
                  </>
                ) : (
                  <>
                    <FormField id="admin-dish-ingredients" label="Ingrediente, separate prin virgulă">
                      <input id="admin-dish-ingredients" value={dishForm.ingredients} onChange={(event) => setDishForm({ ...dishForm, ingredients: event.target.value })} />
                    </FormField>
                    <FormField id="admin-dish-allergens" label="Alergeni, separați prin virgulă">
                      <input id="admin-dish-allergens" value={dishForm.allergens} onChange={(event) => setDishForm({ ...dishForm, allergens: event.target.value })} />
                    </FormField>
                  </>
                )}
              </div>
              <div className="admin-form__actions">
                <ActionButton appearance="primary" disabled={isSaving} type="submit">
                  {isSaving ? "Se salvează…" : editingItem ? "Salvează modificările" : "Adaugă preparatul"}
                </ActionButton>
                {editingItem && <ActionButton appearance="secondary" disabled={isSaving} onClick={cancelEditing} type="button">Anulează</ActionButton>}
              </div>
            </form>

            {menuItems.length === 0 ? (
              <EmptyState title="Catalogul este gol">Adaugă primul preparat folosind formularul de mai sus.</EmptyState>
            ) : (
              <ul className="admin-item-list">
                {menuItems.map((item) => (
                  <li className="admin-item-row" key={item.id}>
                    <div className="admin-item-row__copy">
                      <strong>{item.name}</strong><span>{item.price.toFixed(2)} RON</span>
                      <p>{item.description}</p>
                    </div>
                    <div className="admin-item-row__actions">
                      <ActionButton appearance="secondary" disabled={isSaving} onClick={() => startEditing(item)} type="button">Editează</ActionButton>
                      <ActionButton appearance="quiet" disabled={isSaving} onClick={() => void handleDeleteItem(item)} type="button">Șterge</ActionButton>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section aria-labelledby="admin-menus-heading" className="admin-section">
            <div className="admin-section__heading">
              <div><p className="admin-page__eyebrow">PUBLICARE</p><h2 id="admin-menus-heading">Meniuri zilnice</h2></div>
              <span>{dailyMenus.length} meniuri</span>
            </div>

            <form className="admin-form" onSubmit={(event) => void handleCreateMenu(event)}>
              <h3>Creează un meniu</h3>
              <div className="admin-form__grid">
                <FormField id="admin-menu-date" label="Data meniului">
                  <input id="admin-menu-date" required type="date" value={menuDate} onChange={(event) => setMenuDate(event.target.value)} />
                </FormField>
                <FormField id="admin-menu-cutoff" label="Ora limită pentru comenzi">
                  <input id="admin-menu-cutoff" required type="time" value={orderCutoff} onChange={(event) => setOrderCutoff(event.target.value)} />
                </FormField>
              </div>
              <div className="admin-form__actions">
                <ActionButton appearance="primary" disabled={isSaving} type="submit">Creează ciornă</ActionButton>
              </div>
            </form>

            {dailyMenus.length === 0 ? (
              <EmptyState title="Nu există meniuri zilnice">Creează un meniu ca să-i poți adăuga preparate și să-l publici.</EmptyState>
            ) : (
              <>
                <FormField id="admin-menu-select" label="Meniu selectat">
                  <select id="admin-menu-select" value={selectedMenuId} onChange={(event) => setSelectedMenuId(event.target.value)}>
                    {dailyMenus.map((menu) => (
                      <option key={menu.id} value={menu.id}>{menu.date} — {menu.isPublished ? "publicat" : "ciornă"}</option>
                    ))}
                  </select>
                </FormField>

                {selectedMenu && (
                  <div className="admin-menu-editor">
                    <div className="admin-menu-editor__heading">
                      <div><h3>{selectedMenu.date}</h3><span>{selectedMenu.isPublished ? "Publicat" : "Ciornă"} · Comenzi până la {selectedMenu.orderCutoff.slice(0, 5)}</span></div>
                      {!selectedMenu.isPublished && <ActionButton appearance="primary" disabled={isSaving} onClick={() => void handlePublish()} type="button">Publică meniul</ActionButton>}
                    </div>

                    <div className="admin-entry-add">
                      <FormField id="admin-entry-item" label="Preparat">
                        <select id="admin-entry-item" value={newEntryItemId} onChange={(event) => setNewEntryItemId(event.target.value)}>
                          <option value="">Alege un preparat</option>
                          {menuItems.filter((item) => !entryDrafts.some((entry) => entry.menuItemId === item.id)).map((item) => (
                            <option key={item.id} value={item.id}>{item.name}</option>
                          ))}
                        </select>
                      </FormField>
                      <FormField id="admin-entry-stock" label="Stoc inițial">
                        <input id="admin-entry-stock" min="0" step="1" type="number" value={newEntryStock} onChange={(event) => setNewEntryStock(event.target.value)} />
                      </FormField>
                      <ActionButton appearance="secondary" disabled={isSaving || selectedMenu.isPublished} onClick={addEntry} type="button">Adaugă în meniu</ActionButton>
                    </div>

                    {entryDrafts.length === 0 ? (
                      <EmptyState title="Meniul nu are preparate">Adaugă preparate din catalog folosind selectorul de mai sus.</EmptyState>
                    ) : (
                      <ul className="admin-entry-list">
                        {entryDrafts.map((entry) => {
                          const item = menuItems.find((candidate) => candidate.id === entry.menuItemId);
                          return (
                            <li className="admin-entry-row" key={entry.menuItemId}>
                              <strong>{item?.name ?? "Preparat indisponibil"}</strong>
                              <label>
                                <span>Stoc inițial</span>
                                <input
                                  aria-label={`Stoc pentru ${item?.name ?? "preparat"}`}
                                  disabled={selectedMenu.isPublished}
                                  min="0"
                                  step="1"
                                  type="number"
                                  value={entry.initialStock}
                                  onChange={(event) => {
                                    const nextStock = Number(event.target.value);
                                    setEntryDrafts((current) => current.map((row) => row.menuItemId === entry.menuItemId ? { ...row, initialStock: nextStock } : row));
                                  }}
                                />
                              </label>
                              {!selectedMenu.isPublished && <ActionButton appearance="quiet" disabled={isSaving} onClick={() => setEntryDrafts((current) => current.filter((row) => row.menuItemId !== entry.menuItemId))} type="button">Elimină</ActionButton>}
                            </li>
                          );
                        })}
                      </ul>
                    )}
                    {!selectedMenu.isPublished && <ActionButton appearance="primary" disabled={isSaving} onClick={() => void saveMenuEntries()} type="button">Salvează preparatele și stocurile</ActionButton>}
                  </div>
                )}
              </>
            )}
          </section>
        </div>
      )}
    </main>
  );
}
