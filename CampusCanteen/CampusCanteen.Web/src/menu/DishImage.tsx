import { useState } from "react";
import type { MenuItem } from "../api/menu";

const dishPhotos: Record<string, string> = {
  "salata caesar": "/images/dishes/salata-caesar.webp",
  "paste carbonara": "/images/dishes/paste-carbonara.jpg",
  "ciorba de legume": "/images/dishes/ciorba.jpg",
  "pui cu orez": "/images/dishes/pui-cu-orez.jpg",
  "clatite cu gem": "/images/dishes/clatite-cu-gem.jpg",
  "sarmale cu mamaliga": "/images/dishes/sarmale.jpg",
};

function normalizedDishTitle(value: string): string {
  return value.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase().trim();
}

export function DishImage({ item }: { item: MenuItem }) {
  const [failedUrl, setFailedUrl] = useState<string | null>(null);
  const imageUrl =
    item.imageUrl?.trim() || dishPhotos[normalizedDishTitle(item.title)];
  const safeUrl =
    imageUrl && (/^https?:\/\//i.test(imageUrl) || /^\/(?!\/)/.test(imageUrl));

  return (
    <div className="catalog-image">
      {safeUrl && failedUrl !== imageUrl ? (
        <img
          src={imageUrl}
          alt={item.title}
          loading="lazy"
          onError={() => setFailedUrl(imageUrl)}
        />
      ) : (
        <div
          className="catalog-image-placeholder"
          aria-label="Imagine indisponibila"
        >
          <svg aria-hidden="true" viewBox="0 0 80 80" fill="none">
            <circle cx="40" cy="40" r="29" />
            <circle cx="40" cy="40" r="20" />
            <path d="M7 20v14m5-14v14m-10-14v14m5 0v28m65-42v42m0-42q-12 10 0 20" />
          </svg>
          <span>cantina campus</span>
        </div>
      )}
    </div>
  );
}
