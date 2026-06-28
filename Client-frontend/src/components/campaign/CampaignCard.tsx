import { Link } from "react-router-dom";
import { Users, Clock } from "@phosphor-icons/react";
import type { CampaignSummary } from "@/lib/types";
import { clampPct, daysLeft, fallbackCover, formatUsdt, mediaUrl } from "@/lib/format";
import { Progress } from "@/components/ui/Progress";
import { CategoryChip, StateBadge, NetworkChip } from "./badges";

export function CampaignCard({ c }: { c: CampaignSummary }) {
  const cover = mediaUrl(c.coverImageUrl) ?? fallbackCover(c.address ?? c.id);
  const pct = clampPct(c.progressPercent);
  const days = daysLeft(c.endAt);
  const href = c.address ? `/campaigns/${c.address}` : `/campaigns/${c.id}`;
  const live = c.state === "FUNDING";

  return (
    <Link
      to={href}
      className="group flex flex-col overflow-hidden rounded-2xl border border-line bg-surface transition-[transform,border-color,box-shadow] duration-200 hover:-translate-y-1 hover:border-line-strong hover:shadow-lg hover:shadow-black/5 focus-visible:outline-2"
    >
      <div className="relative aspect-[16/10] overflow-hidden bg-surface-2">
        <img
          src={cover}
          alt={c.title}
          loading="lazy"
          className="size-full object-cover transition-transform duration-500 group-hover:scale-[1.04]"
        />
        <NetworkChip chainId={c.chainId} className="absolute right-3 top-3" />
      </div>

      <div className="flex flex-1 flex-col p-5">
        <div className="mb-3 flex items-center justify-between gap-2">
          <CategoryChip code={c.category} />
          <StateBadge state={c.state} />
        </div>

        <h3 className="line-clamp-2 text-[15px] font-semibold leading-snug tracking-tight text-fg">
          {c.title}
        </h3>

        <div className="mt-auto pt-4">
          <Progress value={pct} className="mb-2.5" />
          <div className="flex items-baseline justify-between">
            <span className="font-mono text-sm font-medium text-fg tnum">
              {formatUsdt(c.fundedAmount, { compact: true })}
              <span className="text-muted"> / {formatUsdt(c.fundingTarget, { compact: true })}</span>
            </span>
            <span className="font-mono text-sm font-semibold text-accent-text tnum">
              {Math.round(pct)}%
            </span>
          </div>

          <div className="mt-3 flex items-center gap-4 border-t border-line pt-3 text-xs text-muted">
            <span className="inline-flex items-center gap-1.5">
              <Users size={14} weight="bold" />
              <span className="tnum">{c.donorCount}</span> người ủng hộ
            </span>
            {c.endAt && (
              <span className="inline-flex items-center gap-1.5">
                <Clock size={14} weight="bold" />
                {live && days > 0 ? (
                  <>
                    còn <span className="tnum">{days}</span> ngày
                  </>
                ) : (
                  "Đã đóng"
                )}
              </span>
            )}
          </div>
        </div>
      </div>
    </Link>
  );
}
