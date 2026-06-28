import { cn } from "@/lib/cn";

/** Shimmer placeholder. Shape it to match the final content (Section 4.5). */
export function Skeleton({ className }: { className?: string }) {
  return (
    <div
      className={cn(
        "animate-pulse rounded-lg bg-surface-2",
        "motion-reduce:animate-none",
        className,
      )}
      aria-hidden
    />
  );
}

/** Card-shaped skeleton matching CampaignCard layout. */
export function CampaignCardSkeleton() {
  return (
    <div className="overflow-hidden rounded-2xl border border-line bg-surface">
      <Skeleton className="aspect-[16/10] rounded-none" />
      <div className="space-y-3 p-5">
        <Skeleton className="h-4 w-20" />
        <Skeleton className="h-5 w-4/5" />
        <Skeleton className="h-2 w-full rounded-full" />
        <div className="flex justify-between pt-1">
          <Skeleton className="h-4 w-24" />
          <Skeleton className="h-4 w-16" />
        </div>
      </div>
    </div>
  );
}
