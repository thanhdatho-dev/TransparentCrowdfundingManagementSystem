import { Badge } from "@/components/ui/Badge";
import {
  MODERATION_LABEL,
  MODERATION_TONE,
  STATUS_LABEL,
  STATUS_TONE,
} from "@/lib/constants";

/** Unified lifecycle status (DRAFT…PUBLISHABLE then chain state). */
export function StatusBadge({ status }: { status: string }) {
  return <Badge tone={STATUS_TONE[status] ?? "neutral"}>{STATUS_LABEL[status] ?? status}</Badge>;
}

/** Moderation overlay. Renders nothing when clear (NONE). */
export function ModerationBadge({ status }: { status: string }) {
  if (!status || status === "NONE") return null;
  return (
    <Badge tone={MODERATION_TONE[status] ?? "neutral"}>
      {MODERATION_LABEL[status] ?? status}
    </Badge>
  );
}
