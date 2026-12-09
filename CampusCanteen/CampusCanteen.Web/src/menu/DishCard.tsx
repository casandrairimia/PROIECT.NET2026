import { displayDishName } from "../displayDishName";
import type { MenuDish } from "../api/menu";
import { DishImage } from "./DishImage";

interface DishCardProps {
  dish: MenuDish;
  quantity: number;
  price: string;
  placingOrder: boolean;
  onWaitlist?: boolean;
  waitlistBusy?: boolean;
  onDetails: (dish: MenuDish) => void;
  onQuantityChange: (dish: MenuDish, change: 1 | -1) => void;
  onToggleWaitlist?: (dish: MenuDish) => void;
}

export function DishCard({
  dish,
  quantity,
  price,
  placingOrder,
  onWaitlist = false,
  waitlistBusy = false,
  onDetails,
  onQuantityChange,
  onToggleWaitlist,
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
        {quantity === 0 ? (
          dish.availableStock <= 0 && onToggleWaitlist ? (
            <button
              aria-label={
                onWaitlist
                  ? `Dezabonează-te de la lista de așteptare pentru ${dish.item.title}`
                  : `Înscrie-te în lista de așteptare pentru ${dish.item.title}`
              }
              className={`waitlist-button ${onWaitlist ? "waitlist-active" : ""}`}
              disabled={waitlistBusy}
              onClick={() => onToggleWaitlist(dish)}
              type="button"
            >
              {waitlistBusy ? "..." : onWaitlist ? "Dezabonare" : "Anunță-mă"}
            </button>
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
          )
        ) : (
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
        )}
      </div>
    </article>
  );
}
