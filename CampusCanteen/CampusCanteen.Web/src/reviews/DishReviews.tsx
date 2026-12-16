import { useEffect, useState } from "react";
import { getDishReviews, type DishReview } from "../api/reviews";
import { ActionButton, FeedbackMessage, LoadingState } from "../components/Ui";
import { RatingStars } from "./RatingStars";
import "./reviews.css";

const dateFormat = new Intl.DateTimeFormat("ro-RO", {
  day: "numeric",
  month: "long",
  year: "numeric",
});
const averageFormat = new Intl.NumberFormat("ro-RO", {
  minimumFractionDigits: 1,
  maximumFractionDigits: 1,
});

function formatCount(count: number) {
  if (count === 1) return "1 review";
  const lastTwoDigits = count % 100;
  const needsDe = count >= 20 && (lastTwoDigits === 0 || lastTwoDigits >= 20);
  return `${count} ${needsDe ? "de " : ""}review-uri`;
}

// Render with key={menuItemId}: each dish starts from its own first page.
export function DishReviews({ menuItemId }: { menuItemId: string }) {
  const [reviews, setReviews] = useState<DishReview[]>([]);
  const [summary, setSummary] = useState<{ average: number | null; total: number } | null>(null);
  const [page, setPage] = useState(1);
  const [hasMore, setHasMore] = useState(false);
  const [loading, setLoading] = useState(true);
  const [failed, setFailed] = useState(false);
  const [retryCount, setRetryCount] = useState(0);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setFailed(false);

    getDishReviews(menuItemId, page)
      .then((result) => {
        if (!active) return;
        // A review added meanwhile shifts the pages, so one may be received twice.
        setReviews((current) => [
          ...current,
          ...result.items.filter((item) => !current.some((known) => known.id === item.id)),
        ]);
        setSummary({ average: result.averageRating, total: result.totalCount });
        setHasMore(result.page * result.pageSize < result.totalCount);
      })
      .catch(() => {
        if (active) setFailed(true);
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    return () => {
      active = false;
    };
  }, [menuItemId, page, retryCount]);

  return (
    <section aria-busy={loading} aria-labelledby="dish-reviews-title" className="dish-reviews">
      <h3 id="dish-reviews-title">Review-uri</h3>

      {summary && summary.average !== null && (
        <p className="review-summary">
          <strong>{averageFormat.format(summary.average)}</strong> din 5 · {formatCount(summary.total)}
        </p>
      )}
      {summary?.total === 0 && <p>Acest preparat nu are încă review-uri.</p>}

      {reviews.length > 0 && (
        <ul className="review-list">
          {reviews.map((review) => (
            <li key={review.id}>
              <div className="review-meta">
                <RatingStars rating={review.rating} />
                <time dateTime={review.createdAt}>{dateFormat.format(new Date(review.createdAt))}</time>
              </div>
              {review.comment && <p className="review-comment">{review.comment}</p>}
            </li>
          ))}
        </ul>
      )}

      {loading && <LoadingState>Se încarcă review-urile...</LoadingState>}
      {failed && (
        <>
          <FeedbackMessage kind="error">Review-urile nu au putut fi încărcate.</FeedbackMessage>
          <ActionButton className="review-link" onClick={() => setRetryCount((count) => count + 1)} type="button">
            Încearcă din nou
          </ActionButton>
        </>
      )}
      {!loading && !failed && hasMore && (
        <ActionButton className="review-link" onClick={() => setPage((current) => current + 1)} type="button">
          Vezi mai multe review-uri
        </ActionButton>
      )}
    </section>
  );
}
