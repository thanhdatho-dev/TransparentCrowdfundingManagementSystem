import { Link } from "react-router-dom";
import { cn } from "@/lib/cn";

/** Simple geometric cairn mark (stacked stones) — a single, simple geometric logo. */
export function CairnMark({ size = 26, className }: { size?: number; className?: string }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 32 32"
      fill="none"
      className={className}
      aria-hidden
    >
      <ellipse cx="16" cy="24.5" rx="9.5" ry="3.6" className="fill-accent" />
      <ellipse cx="16" cy="17.6" rx="6.8" ry="3.1" className="fill-accent" opacity="0.82" />
      <ellipse cx="16" cy="11.4" rx="4.6" ry="2.6" className="fill-accent" opacity="0.66" />
      <circle cx="16" cy="6.4" r="2.4" className="fill-accent" opacity="0.5" />
    </svg>
  );
}

export function Logo({ className }: { className?: string }) {
  return (
    <Link
      to="/"
      className={cn("inline-flex items-center gap-2 font-semibold tracking-tight", className)}
      aria-label="Cairn home"
    >
      <CairnMark />
      <span className="text-lg text-fg">Cairn</span>
    </Link>
  );
}
