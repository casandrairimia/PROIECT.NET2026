import { displayDishName } from "../displayDishName";
import type { MenuDish } from "../api/menu";
import { DishImage } from "./DishImage";

interface DishCardProps {
  dish: MenuDish;
  favorite: boolean;
  savingFavorite: boolean;
  onFavorite?: () => void;
  quantity: number;
  price: string;
  placingOrder: boolean;
  waitlistState: "idle" | "pending" | "joined";
  waitlistMessage: string;
  onDetails: (dish: MenuDish) => void;
  onQuantityChange: (dish: MenuDish, change: 1 | -1) => void;
  onJoinWaitlist: (dish: MenuDish) => void;
}

export function DishCard({
  dish,
  favorite,
  savingFavorite,
  onFavorite,
  quantity,
  price,
  placingOrder,
  waitlistState,
  waitlistMessage,
  onDetails,
  onQuantityChange,
  onJoinWaitlist,
}: DishCardProps) {
  return (
    <article className={`dish-card ${quantity > 0 ? "dish-in-cart" : ""}`}>
      <button
        className="dish-image-button"
        type="button"
        onClick={() => onDetails(dish)}
        aria-label={`Vezi detalii pentru ${dish.item.title}`}
      >
        <DishImage item={dish.item} />
        {quantity > 0 && (
          <span className="dish-selected-badge">{quantity} in cos</span>
        )}
      </button>
      {onFavorite && (
        <button type="button" className="dish-heart" aria-pressed={favorite}
          aria-label={`Favorit: ${dish.item.title}`} disabled={savingFavorite}
          onClick={onFavorite}>
          {favorite ? "♥" : "♡"}
        </button>
      )}
      <div className="dish-copy">
        <p className="dish-stock">
          {dish.availableStock > 0
            ? `${dish.availableStock} disponibile`
            : "Stoc epuizat"}
        </p>
        <h2>
          <button
            className="dish-title-button"
            type="button"
            onClick={() => onDetails(dish)}
          >
            {displayDishName(dish.item.title)}
          </button>
        </h2>
        {dish.item.description && (
          <p className="dish-description">{dish.item.description}</p>
        )}
        {dish.item.allergens.length > 0 && (
          <p className="dish-allergens" title={dish.item.allergens.join(", ")}>
            Alergeni: {dish.item.allergens.join(", ")}
          </p>
        )}
      </div>
      <div className="dish-purchase">
        <strong>{price}</strong>
        {quantity > 0 ? (
          <div
            aria-label={`${quantity} porții: ${dish.item.title}`}
            className="quantity-control"
          >
            <button
              aria-label={`Elimină o porție de ${dish.item.title}`}
              disabled={placingOrder}
              onClick={() => onQuantityChange(dish, -1)}
              type="button"
            >
              −
            </button>
            <span>{quantity}</span>
            <button
              aria-label={`Adaugă o porție de ${dish.item.title}`}
              disabled={placingOrder || quantity >= dish.availableStock}
              onClick={() => onQuantityChange(dish, 1)}
              type="button"
            >
              +
            </button>
          </div>
        ) : dish.availableStock <= 0 ? (
          <div className="waitlist-control">
            <button
              className="waitlist-button"
              type="button"
              disabled={placingOrder || waitlistState !== "idle"}
              onClick={() => onJoinWaitlist(dish)}
            >
              {waitlistState === "pending"
                ? "Se înscrie..."
                : waitlistState === "joined"
                  ? "Ești pe listă"
                  : "Anunță-mă când revine"}
            </button>
            {waitlistMessage && (
              <span className="waitlist-message" role="status">
                {waitlistMessage}
              </span>
            )}
          </div>
        ) : (
          <button
            aria-label={`Adaugă ${dish.item.title} în comandă`}
            className="add-dish-button"
            disabled={placingOrder || dish.availableStock <= 0}
            onClick={() => onQuantityChange(dish, 1)}
            type="button"
          >
            +
          </button>
        )}
      </div>
    </article>
  );
}
