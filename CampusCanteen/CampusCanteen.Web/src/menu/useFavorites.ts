import { useEffect, useRef, useState } from "react";
import { ApiError, getJson, requestJson } from "../api/client";

interface Favorite {
  id: string;
  title: string;
}

const path = "/api/v1/student/favorites";

export function useFavorites(token: string, onExpired: () => void) {
  const [items, setItems] = useState<Favorite[]>([]);
  const [busy, setBusy] = useState(true);
  const [error, setError] = useState("");
  const [reload, setReload] = useState(0);

  const generation = useRef(0);

  useEffect(() => {
    let active = true;
    const current = ++generation.current;
    setItems([]);
    if (!token) return () => {
      active = false;
    };
    setBusy(true);
    setError("");
    getJson<Favorite[]>(path, token)
      .then((list) => {
        if (active && current === generation.current) setItems(list);
      })
      .catch((reason) => {
        if (!active || current !== generation.current) return;
        if (reason instanceof ApiError && reason.status === 401) onExpired();
        else setError("Nu am putut încărca favoritele.");
      })
      .finally(() => {
        if (active && current === generation.current) setBusy(false);
      });
    return () => {
      active = false;
    };
  }, [token, reload, onExpired]);

  function contains(id: string) {
    return items.some((item) => item.id === id);
  }

  async function toggle(item: Favorite) {
    if (busy || error) return;
    const session = generation.current;
    const remove = contains(item.id);
    setBusy(true);
    try {
      await requestJson<void>(path + "/" + item.id, remove ? "DELETE" : "PUT", undefined, token);
      if (session !== generation.current) return;
      setItems((current) => remove
        ? current.filter((dish) => dish.id !== item.id)
        : [...current, { id: item.id, title: item.title }]);
    } catch (reason) {
      if (session !== generation.current) return;
      if (reason instanceof ApiError && reason.status === 401) onExpired();
      else setError("Nu am putut actualiza favoritele.");
    } finally {
      if (session === generation.current) setBusy(false);
    }
  }

  return { items, contains, toggle, error, disabled: busy || !!error,
    retry: () => setReload((value) => value + 1) };
}

export type Favorites = ReturnType<typeof useFavorites>;
