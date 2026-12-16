export function normalizeSearch(value: string): string {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .trim()
    .toLocaleLowerCase("ro");
}

export type DishCategory =
  | "Ciorbe & supe"
  | "Fel principal"
  | "Garnituri"
  | "Salate"
  | "Desert"
  | "Paine"
  | "Alte preparate";

export function classifyDishCategory(
  title: string,
  description = "",
  ingredients: string[] = [],
): DishCategory {
  const text = normalizeSearch([title, description, ...ingredients].join(" "));

  if (/ciorb|supa|bors/.test(text)) return "Ciorbe & supe";
  if (/salata|castraveti|varza/.test(text)) return "Salate";
  if (/desert|savarin|clatite|prajitur|tort|inghetata|papanas|gogosi/.test(text)) return "Desert";
  if (/paine|japoneza|chifla|bagheta/.test(text)) return "Paine";
  if (/garnitura|orez|cartofi|piure|paste|pilaf|legume fierte|fasole/.test(text)) return "Garnituri";
  if (/snitzel|snitel|pui|porc|vita|curcan|chiftea|friptur|sarmale|frigarui|pulpa|piept|mititei|musaca/.test(text)) return "Fel principal";

  return "Alte preparate";
}
