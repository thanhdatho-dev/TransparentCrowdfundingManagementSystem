import { cn } from "@/lib/cn";
import type { FilterOption } from "@/lib/constants";

/**
 * Segmented status filter used by the admin list pages (Awaiting review, Reports, Appeals).
 * Selecting an option calls onChange with its value; the parent resets paging and refetches.
 */
export function FilterChips({
  options,
  value,
  onChange,
  label = "Bộ lọc",
}: {
  options: FilterOption[];
  value: string;
  onChange: (value: string) => void;
  label?: string;
}) {
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="text-sm text-muted">{label}:</span>
      {options.map((o) => {
        const active = o.value === value;
        return (
          <button
            key={o.value || "all"}
            type="button"
            onClick={() => onChange(o.value)}
            aria-pressed={active}
            className={cn(
              "rounded-full border px-3 py-1 text-sm font-medium transition",
              active
                ? "border-accent bg-accent-soft text-accent-soft-fg"
                : "border-line text-muted hover:border-line-strong hover:text-fg",
            )}
          >
            {o.label}
          </button>
        );
      })}
    </div>
  );
}
