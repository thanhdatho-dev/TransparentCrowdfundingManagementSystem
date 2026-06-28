import { useSearchParams } from "react-router-dom";
import { MagnifyingGlass } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { CampaignCard } from "@/components/campaign/CampaignCard";
import { CampaignCardSkeleton } from "@/components/ui/Skeleton";
import { EmptyState, ErrorState } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { CATEGORY_ICON } from "@/components/campaign/badges";
import { useCampaigns } from "@/hooks/queries";
import { CATEGORIES, STATE_LABEL } from "@/lib/constants";
import { errorMessage } from "@/lib/api";
import { cn } from "@/lib/cn";

const PAGE_SIZE = 12;
// FAIL ("did not fund") and EXPIRED campaigns are never listed publicly (the API hides them
// unconditionally), so they're intentionally absent from the filter options.
const STATUS_OPTIONS = ["FUNDING", "ACTIVE", "COMPLETED"];

export function Explore() {
  const [params, setParams] = useSearchParams();
  const category = params.get("category") ?? "";
  const status = params.get("status") ?? "";
  const page = Math.max(1, Number(params.get("page")) || 1);

  const update = (patch: Record<string, string | number | null>) => {
    const next = new URLSearchParams(params);
    for (const [k, v] of Object.entries(patch)) {
      if (v === null || v === "") next.delete(k);
      else next.set(k, String(v));
    }
    // any filter change resets paging
    if (!("page" in patch)) next.delete("page");
    setParams(next, { replace: true });
  };

  const { data, isLoading, isError, error, refetch, isFetching } = useCampaigns({
    category: category || undefined,
    status: status || undefined,
    page,
    pageSize: PAGE_SIZE,
  });

  const items = data?.items ?? [];

  return (
    <Container className="py-10 sm:py-14">
      <header className="flex flex-col gap-2">
        <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-4xl">
          Khám phá chiến dịch
        </h1>
        <p className="text-muted">Ủng hộ một mục đích đã được xác minh. Mọi khoản quyên góp đều được ghi nhận on-chain.</p>
      </header>

      {/* Filters */}
      <div className="mt-8 flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
        <div className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1 scrollbar-thin">
          <Chip active={!category} onClick={() => update({ category: null })}>
            Tất cả lĩnh vực
          </Chip>
          {CATEGORIES.map((c) => {
            const Icon = CATEGORY_ICON[c.code];
            return (
              <Chip
                key={c.code}
                active={category === c.code}
                onClick={() => update({ category: c.code })}
              >
                {Icon && <Icon size={15} weight="bold" />}
                {c.label}
              </Chip>
            );
          })}
        </div>

        <div className="flex shrink-0 items-center gap-2">
          <label htmlFor="status" className="text-sm text-muted">
            Trạng thái
          </label>
          <select
            id="status"
            value={status}
            onChange={(e) => update({ status: e.target.value || null })}
            className="h-9 rounded-xl border border-line bg-surface px-3 text-sm text-fg"
          >
            <option value="">Tất cả</option>
            {STATUS_OPTIONS.map((s) => (
              <option key={s} value={s}>
                {STATE_LABEL[s] ?? s}
              </option>
            ))}
          </select>
        </div>
      </div>

      {/* Grid */}
      <div className="mt-8" aria-busy={isFetching}>
        {isError ? (
          <ErrorState message={errorMessage(error)} onRetry={() => refetch()} />
        ) : isLoading ? (
          <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
            {Array.from({ length: 6 }).map((_, i) => (
              <CampaignCardSkeleton key={i} />
            ))}
          </div>
        ) : items.length === 0 ? (
          <EmptyState
            icon={MagnifyingGlass}
            title="Chưa có chiến dịch nào ở đây"
            description={
              category || status
                ? "Hãy thử một danh mục hoặc bộ lọc trạng thái khác."
                : "Các chiến dịch vừa phát hành sẽ xuất hiện khi bộ lập chỉ mục cập nhật xong. Vui lòng quay lại sau ít phút."
            }
          />
        ) : (
          <>
            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
              {items.map((c) => (
                <CampaignCard key={c.id} c={c} />
              ))}
            </div>
            <Pagination
              page={page}
              totalPages={data?.totalPages ?? 1}
              onChange={(p) => update({ page: p })}
              className="mt-10"
            />
          </>
        )}
      </div>
    </Container>
  );
}

function Chip({
  active,
  onClick,
  children,
}: {
  active: boolean;
  onClick: () => void;
  children: React.ReactNode;
}) {
  return (
    <button
      onClick={onClick}
      className={cn(
        "inline-flex shrink-0 items-center gap-1.5 rounded-full border px-3.5 py-2 text-sm font-medium transition-colors",
        active
          ? "border-accent bg-accent-soft text-accent-soft-fg"
          : "border-line bg-surface text-muted hover:text-fg",
      )}
    >
      {children}
    </button>
  );
}
