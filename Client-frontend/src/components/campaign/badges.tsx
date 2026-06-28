import {
  FirstAidKitIcon,
  GraduationCapIcon,
  LifebuoyIcon,
  BuildingsIcon,
  HandHeartIcon,
  type Icon,
} from "@phosphor-icons/react";
import { Badge } from "@/components/ui/Badge";
import { STATE_LABEL, STATE_TONE, STATUS_LABEL, STATUS_TONE, WEB2_LABEL } from "@/lib/constants";

const LIVE_STATES = new Set(["FUNDING", "ACTIVE"]);

/** On-chain campaign state. Dot only for live states (real semantic signal). */
export function StateBadge({ state }: { state: string }) {
  const tone = STATE_TONE[state] ?? "neutral";
  const label = STATE_LABEL[state] ?? state;
  return (
    <Badge tone={tone} dot={LIVE_STATES.has(state)}>
      {label}
    </Badge>
  );
}

/** Unified lifecycle badge (drafts + published) using the backend `status` field. */
export function StatusBadge({ status }: { status: string }) {
  const tone = STATUS_TONE[status] ?? "neutral";
  const label = STATUS_LABEL[status] ?? status;
  return (
    <Badge tone={tone} dot={LIVE_STATES.has(status)}>
      {label}
    </Badge>
  );
}

/** Web2 lifecycle status for creator/admin surfaces. */
export function Web2Badge({ status }: { status: string }) {
  const tone =
    status === "PUBLISHED" || status === "VERIFIED"
      ? "accent"
      : status === "REJECTED"
        ? "danger"
        : status === "PENDING"
          ? "warn"
          : "neutral";
  return <Badge tone={tone}>{WEB2_LABEL[status] ?? status}</Badge>;
}

export function ModerationBadge({ status }: { status: string }) {
  if (!status || status === "NONE") return null;
  const tone = status === "BANNED" ? "danger" : "warn";
  const label =
    status === "UNDER_APPEAL"
      ? "Đang kháng nghị"
      : status === "REPORTED"
        ? "Bị báo cáo"
        : status === "SUSPENDED"
          ? "Đã tạm ẩn"
          : "Đã bị cấm";
  return <Badge tone={tone}>{label}</Badge>;
}

export const CATEGORY_ICON: Record<string, Icon> = {
  medical: FirstAidKitIcon,
  education: GraduationCapIcon,
  disaster_relief: LifebuoyIcon,
  infrastructure: BuildingsIcon,
  hardship: HandHeartIcon,
};

import { CATEGORY_LABEL, chainNameFor } from "@/lib/constants";
import { cn } from "@/lib/cn";

/** Network the campaign accepts donations on (per-campaign chain). */
export function NetworkChip({ chainId, className }: { chainId?: number; className?: string }) {
  if (!chainId || chainId <= 0) return null;
  const name = chainNameFor(chainId);
  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 rounded-full border border-line bg-surface/80 px-2.5 py-1 text-xs font-medium text-muted backdrop-blur",
        className,
      )}
      title={`Chiến dịch này hoạt động trên ${name} — quyên góp bằng USDT trên mạng lưới này.`}
    >
      <span className="size-1.5 rounded-full bg-accent" />
      {name}
    </span>
  );
}

/** Category chip — neutral fill, distinct icon (accent stays locked to emerald). */
export function CategoryChip({
  code,
  className,
  withIcon = true,
}: {
  code: string;
  className?: string;
  withIcon?: boolean;
}) {
  const Ico = CATEGORY_ICON[code];
  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 rounded-full bg-surface-2 px-2.5 py-1 text-xs font-medium text-muted",
        className,
      )}
    >
      {withIcon && Ico && <Ico size={13} weight="bold" />}
      {CATEGORY_LABEL[code] ?? code}
    </span>
  );
}
