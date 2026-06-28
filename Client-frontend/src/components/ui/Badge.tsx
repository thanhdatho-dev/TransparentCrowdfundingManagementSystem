import type { ReactNode } from "react";
import { cn } from "@/lib/cn";

type Tone = "accent" | "info" | "neutral" | "danger" | "warn";

const tones: Record<Tone, string> = {
  accent: "bg-accent-soft text-accent-soft-fg",
  info: "bg-info-soft text-info",
  neutral: "bg-surface-2 text-muted",
  danger: "bg-danger-soft text-danger",
  warn: "bg-warn-soft text-warn",
};

/**
 * Status pill. Color carries real semantic state (on-chain status), which is
 * the sanctioned exception to the single-accent lock.
 */
export function Badge({
  tone = "neutral",
  children,
  className,
  dot,
}: {
  tone?: Tone;
  children: ReactNode;
  className?: string;
  /** Show a state dot — only used for live on-chain states, never decoration. */
  dot?: boolean;
}) {
  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-medium",
        tones[tone],
        className,
      )}
    >
      {dot && <span className="size-1.5 rounded-full bg-current" aria-hidden />}
      {children}
    </span>
  );
}
