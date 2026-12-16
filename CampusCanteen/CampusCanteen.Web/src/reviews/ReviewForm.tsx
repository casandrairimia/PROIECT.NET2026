import { useId, useState, type FormEvent } from "react";
import { ApiError } from "../api/client";
import { createReview, MAX_COMMENT_LENGTH, type MyReview } from "../api/reviews";
import { ActionButton, FeedbackMessage, FormField } from "../components/Ui";
import { RATINGS } from "./ratingValues";
import { RatingStars } from "./RatingStars";
import "./reviews.css";

interface ReviewFormProps {
  accessToken: string;
  menuItemId: string;
  dishName: string;
  review?: MyReview;
  onCreated: (review: MyReview) => void;
  onConflict: () => void;
}

export function ReviewForm({
  accessToken,
  menuItemId,
  dishName,
  review,
  onCreated,
  onConflict,
}: ReviewFormProps) {
  const id = useId();
  const [open, setOpen] = useState(false);
  const [rating, setRating] = useState(0);
  const [comment, setComment] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState("");

  if (review) {
    return (
      <div className="my-review">
        <p className="my-review-rating">
          Ai evaluat acest preparat <RatingStars rating={review.rating} />
        </p>
        {review.comment && <p className="review-comment">{review.comment}</p>}
      </div>
    );
  }

  if (!open) {
    return (
      <div className="my-review">
        <ActionButton
          aria-label={`Evaluează ${dishName}`}
          className="review-link"
          onClick={() => setOpen(true)}
          type="button"
        >
          Evaluează preparatul
        </ActionButton>
      </div>
    );
  }

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (submitting) return;
    if (rating === 0) {
      setError("Alege o notă de la 1 la 5.");
      return;
    }

    setSubmitting(true);
    setError("");
    try {
      onCreated(await createReview(accessToken, menuItemId, rating, comment));
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError.message
          : "Review-ul nu a putut fi trimis. Încearcă din nou.",
      );
      // The dish may have been reviewed from another tab; the parent refreshes the list.
      if (requestError instanceof ApiError && requestError.status === 409) onConflict();
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <form aria-label={`Review pentru ${dishName}`} className="review-form" onSubmit={submit}>
      <fieldset className="rating-input" disabled={submitting}>
        <legend>Nota ta</legend>
        {RATINGS.map((value) => (
          <label className={value <= rating ? "star-filled" : "star-empty"} key={value}>
            <input
              aria-label={`${value} din 5`}
              checked={rating === value}
              name={`${id}-rating`}
              onChange={() => {
                setRating(value);
                setError("");
              }}
              type="radio"
              value={value}
            />
            <span aria-hidden="true">★</span>
          </label>
        ))}
      </fieldset>

      <FormField
        hint={`${comment.length}/${MAX_COMMENT_LENGTH} caractere`}
        id={`${id}-comment`}
        label="Comentariu (opțional)"
      >
        <textarea
          aria-describedby={`${id}-comment-hint`}
          disabled={submitting}
          id={`${id}-comment`}
          maxLength={MAX_COMMENT_LENGTH}
          onChange={(event) => setComment(event.target.value)}
          rows={3}
          value={comment}
        />
      </FormField>

      {error && <FeedbackMessage kind="error">{error}</FeedbackMessage>}

      <div className="review-form-actions">
        <ActionButton appearance="primary" className="review-submit" disabled={submitting} type="submit">
          {submitting ? "Se trimite..." : "Trimite review-ul"}
        </ActionButton>
        <ActionButton
          className="review-link"
          disabled={submitting}
          onClick={() => {
            setOpen(false);
            setError("");
          }}
          type="button"
        >
          Renunță
        </ActionButton>
      </div>
    </form>
  );
}
