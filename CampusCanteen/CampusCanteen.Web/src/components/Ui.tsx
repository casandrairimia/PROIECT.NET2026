import type { ButtonHTMLAttributes, HTMLAttributes, ReactNode } from "react";

type ActionButtonProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  appearance?: "primary" | "secondary" | "quiet";
};

export function ActionButton({
  appearance = "quiet",
  className = "",
  ...props
}: ActionButtonProps) {
  return (
    <button
      {...props}
      className={`ui-button ui-button--${appearance} ${className}`.trim()}
    />
  );
}

type FormFieldProps = {
  id: string;
  label: string;
  hint?: string;
  hintId?: string;
  children: ReactNode;
  className?: string;
};

export function FormField({
  id,
  label,
  hint,
  hintId = `${id}-hint`,
  children,
  className = "",
}: FormFieldProps) {
  return (
    <div className={`form-field ${className}`.trim()}>
      <label htmlFor={id}>{label}</label>
      {children}
      {hint && <p className="field-hint" id={hintId}>{hint}</p>}
    </div>
  );
}

type MessageKind = "info" | "success" | "error";

export function FeedbackMessage({
  children,
  kind = "info",
  className = "",
}: {
  children: ReactNode;
  kind?: MessageKind;
  className?: string;
}) {
  return (
    <p
      aria-live={kind === "error" ? "assertive" : "polite"}
      className={`ui-feedback ui-feedback--${kind} ${className}`.trim()}
      role={kind === "error" ? "alert" : "status"}
    >
      {children}
    </p>
  );
}

export function LoadingState({ children }: { children: ReactNode }) {
  return <p aria-live="polite" className="ui-state ui-state--loading" role="status">{children}</p>;
}

export function EmptyState({
  title,
  children,
}: {
  title: string;
  children?: ReactNode;
}) {
  return (
    <div className="ui-state ui-state--empty">
      <p className="ui-state-title">{title}</p>
      {children && <p>{children}</p>}
    </div>
  );
}

export function ContentPanel({
  children,
  className = "",
  ...props
}: HTMLAttributes<HTMLElement>) {
  return <article {...props} className={`ui-content-panel ${className}`.trim()}>{children}</article>;
}

export function DisclosurePanel({
  children,
  summary,
  className = "",
  defaultOpen = false,
  ...props
}: HTMLAttributes<HTMLDetailsElement> & {
  summary: ReactNode;
  defaultOpen?: boolean;
}) {
  return (
    <details {...props} className={`ui-disclosure-panel ${className}`.trim()} open={defaultOpen}>
      <summary className="ui-disclosure-summary">
        {summary}
        <span aria-hidden="true" className="ui-disclosure-chevron">⌄</span>
      </summary>
      <div className="ui-disclosure-content">{children}</div>
    </details>
  );
}

export function PageTransition({ children, className = "" }: {
  children: ReactNode;
  className?: string;
}) {
  return <div className={`page-transition ${className}`.trim()}>{children}</div>;
}
