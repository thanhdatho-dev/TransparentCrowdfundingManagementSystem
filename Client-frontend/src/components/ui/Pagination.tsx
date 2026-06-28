import { CaretLeft, CaretRight } from "@phosphor-icons/react";
import { cn } from "@/lib/cn";

export function Pagination({
  page,
  totalPages,
  onChange,
  className,
}: {
  page: number;
  totalPages: number;
  onChange: (page: number) => void;
  className?: string;
}) {
  if (totalPages <= 1) return null;
  const btn =
    "inline-flex h-9 items-center gap-1.5 rounded-xl border border-line px-3 text-sm font-medium text-fg transition-colors hover:bg-surface-2 disabled:pointer-events-none disabled:opacity-40";
  return (
    <nav className={cn("flex items-center justify-between gap-4", className)} aria-label="Phân trang">
      <button className={btn} onClick={() => onChange(page - 1)} disabled={page <= 1}>
        <CaretLeft size={15} weight="bold" /> Trước
      </button>
      <span className="text-sm text-muted tnum">
        Trang {page} / {totalPages}
      </span>
      <button className={btn} onClick={() => onChange(page + 1)} disabled={page >= totalPages}>
        Sau <CaretRight size={15} weight="bold" />
      </button>
    </nav>
  );
}
