import type { ReactNode } from "react";
import { CircleNotch, Warning, type Icon } from "@phosphor-icons/react";
import { cn } from "@/lib/cn";

export function Spinner({ className, size = 20 }: { className?: string; size?: number }) {
  return <CircleNotch size={size} weight="bold" className={cn("animate-spin text-accent", className)} />;
}

export function Loading({ label = "Đang tải", className }: { label?: string; className?: string }) {
  return (
    <div className={cn("flex items-center justify-center gap-3 py-16 text-muted", className)}>
      <Spinner />
      <span className="text-sm">{label}</span>
    </div>
  );
}

/** Composed empty state — beautiful, indicates how to populate (Section 4.5). */
export function EmptyState({
  icon: Icon,
  title,
  description,
  action,
  className,
}: {
  icon: Icon;
  title: string;
  description?: string;
  action?: ReactNode;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface/50 px-6 py-16 text-center",
        className,
      )}
    >
      <div className="mb-4 grid size-14 place-items-center rounded-2xl bg-surface-2 text-faint">
        <Icon size={26} weight="regular" />
      </div>
      <h3 className="text-base font-semibold text-fg">{title}</h3>
      {description && <p className="mt-1.5 max-w-sm text-sm text-muted">{description}</p>}
      {action && <div className="mt-5">{action}</div>}
    </div>
  );
}

/** Inline error with retry. */
export function ErrorState({
  message,
  onRetry,
  className,
}: {
  message: string;
  onRetry?: () => void;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "flex flex-col items-center justify-center rounded-2xl border border-danger/30 bg-danger-soft px-6 py-12 text-center",
        className,
      )}
      role="alert"
    >
      <Warning size={26} weight="fill" className="mb-3 text-danger" />
      <p className="max-w-md text-sm text-fg">{message}</p>
      {onRetry && (
        <button
          onClick={onRetry}
          className="mt-4 rounded-xl border border-line-strong px-4 py-2 text-sm font-medium text-fg transition-colors hover:bg-surface-2"
        >
          Thử lại
        </button>
      )}
    </div>
  );
}
