import { clampPct } from "@/lib/format";
import { cn } from "@/lib/cn";

/** Funding progress bar — real product data, accent fill, accessible. */
const TONE_FILL: Record<"accent" | "neutral" | "info", string> = {
  accent: "bg-accent",
  info: "bg-info",
  neutral: "bg-line-strong",
};

export function Progress({
  value,
  className,
  tone = "accent",
}: {
  value: number;
  className?: string;
  tone?: "accent" | "neutral" | "info";
}) {
  const pct = clampPct(value);
  return (
    <div
      className={cn("h-2 w-full overflow-hidden rounded-full bg-surface-2", className)}
      role="progressbar"
      aria-valuenow={Math.round(pct)}
      aria-valuemin={0}
      aria-valuemax={100}
    >
      <div
        className={cn("h-full rounded-full transition-[width] duration-500 ease-out", TONE_FILL[tone])}
        style={{ width: `${pct}%` }}
      />
    </div>
  );
}
