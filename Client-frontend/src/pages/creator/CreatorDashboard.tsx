import { useState } from "react";
import { Link } from "react-router-dom";
import { Plus, Megaphone, CaretRight, Warning } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card } from "@/components/ui/Card";
import { ButtonLink } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/Skeleton";
import { EmptyState, ErrorState } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { StatusBadge } from "@/components/campaign/badges";
import { Progress } from "@/components/ui/Progress";
import { useMyCampaigns, useAppealCases } from "@/hooks/queries";
import { clampPct, fallbackCover, formatUsdt, formatDateTime, mediaUrl } from "@/lib/format";
import { errorMessage } from "@/lib/api";
import type { CampaignSummary } from "@/lib/types";

export function CreatorDashboard() {
  const [page, setPage] = useState(1);
  const { data, isLoading, isError, error, refetch } = useMyCampaigns(page, true);
  const { data: appealCases } = useAppealCases(true);
  const openAppeals = appealCases?.filter((c) => c.canAppeal).length ?? 0;
  const items = data?.items ?? [];

  return (
    <Container className="py-10 sm:py-12">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-4xl">Chiến dịch của tôi</h1>
          <p className="mt-2 text-muted">Bản nháp, chiến dịch đang duyệt và các chiến dịch đang gây quỹ.</p>
        </div>
        <ButtonLink to="/creator/new">
          <Plus size={17} weight="bold" /> Chiến dịch mới
        </ButtonLink>
      </div>

      {/* Open appeals callout */}
      {openAppeals > 0 && (
        <Link
          to="/creator/appeals"
          className="mt-8 flex items-start gap-3 rounded-2xl border border-warn/30 bg-warn-soft p-4 transition-colors hover:border-warn/60"
        >
          <Warning size={20} weight="fill" className="mt-0.5 shrink-0 text-warn" />
          <div className="text-sm">
            <p className="font-medium text-fg">
              {openAppeals} chiến dịch có thể kháng nghị
            </p>
            <p className="mt-0.5 text-muted">
              Hãy phản hồi trước hạn để các chiến dịch liên quan không bị tự động cấm.
            </p>
          </div>
        </Link>
      )}

      <div className="mt-8">
        {isError ? (
          <ErrorState message={errorMessage(error)} onRetry={() => refetch()} />
        ) : isLoading ? (
          <div className="space-y-3">
            {Array.from({ length: 3 }).map((_, i) => (
              <Skeleton key={i} className="h-24 w-full rounded-2xl" />
            ))}
          </div>
        ) : items.length === 0 ? (
          <EmptyState
            icon={Megaphone}
            title="Chưa có chiến dịch nào"
            description="Tạo chiến dịch đầu tiên của bạn. Lưu bản nháp, được duyệt, rồi phát hành on-chain."
            action={
              <ButtonLink to="/creator/new">
                <Plus size={17} weight="bold" /> Tạo chiến dịch
              </ButtonLink>
            }
          />
        ) : (
          <>
            <div className="space-y-3">
              {items.map((c) => (
                <CampaignRow key={c.id} c={c} />
              ))}
            </div>
            <Pagination
              page={page}
              totalPages={data?.totalPages ?? 1}
              onChange={setPage}
              className="mt-8"
            />
          </>
        )}
      </div>
    </Container>
  );
}

function CampaignRow({ c }: { c: CampaignSummary }) {
  const published = !!c.address;
  const to = published ? `/campaigns/${c.address}` : `/creator/draft/${c.id}`;
  const cover = mediaUrl(c.coverImageUrl) ?? fallbackCover(c.address ?? c.id, 200, 200);

  return (
    <Link to={to}>
      <Card className="flex items-center gap-4 p-3 transition-colors hover:border-line-strong hover:bg-surface-2">
        <img src={cover} alt="" className="size-16 shrink-0 rounded-xl object-cover" />
        <div className="min-w-0 flex-1">
          <div className="flex items-center gap-2">
            <h3 className="truncate font-medium text-fg">{c.title}</h3>
            <StatusBadge status={c.status} />
          </div>
          {published ? (
            <div className="mt-2 max-w-sm">
              <Progress value={clampPct(c.progressPercent)} />
              <p className="mt-1.5 font-mono text-xs text-muted tnum">
                {formatUsdt(c.fundedAmount)} / {formatUsdt(c.fundingTarget)} USDT
              </p>
            </div>
          ) : (
            <p className="mt-1 text-xs text-muted">
              Mục tiêu {formatUsdt(c.fundingTarget)} USDT
              {c.endAt ? ` · kết thúc ${formatDateTime(c.endAt)}` : ""}
            </p>
          )}
        </div>
        <CaretRight size={18} weight="bold" className="shrink-0 text-faint" />
      </Card>
    </Link>
  );
}
