import { RATINGS } from "./ratingValues";

export function RatingStars({ rating }: { rating: number }) {
  return (
    <span aria-label={`Nota ${rating} din 5`} className="rating-stars" role="img">
      {RATINGS.map((value) => (
        <span aria-hidden="true" className={value <= rating ? "star-filled" : "star-empty"} key={value}>
          ★
        </span>
      ))}
    </span>
  );
}
