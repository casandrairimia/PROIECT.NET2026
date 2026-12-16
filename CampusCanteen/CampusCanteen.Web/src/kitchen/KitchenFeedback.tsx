import type { ActionFeedback } from "./kitchenFormat";

export function KitchenFeedback({ feedback, onClose }: { feedback: ActionFeedback | null; onClose: () => void }) {
  return (
    <div className="kitchen-feedback-region" aria-live="polite">
      {feedback && <div className={`kitchen-feedback is-${feedback.kind}`} role={feedback.kind === "error" ? "alert" : "status"}>
        <span aria-hidden="true">{feedback.kind === "success" ? "✓" : "!"}</span>
        <p>{feedback.text}</p>
        <button type="button" onClick={onClose} aria-label="Închide mesajul">×</button>
      </div>}
    </div>
  );
}
