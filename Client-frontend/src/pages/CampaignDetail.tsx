import { useEffect, useRef, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useQueryClient } from "@tanstack/react-query";
import { CaretLeftIcon, ArrowSquareOutIcon, Broadcast, Clock, Calendar } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card, CardBody } from "@/components/ui/Card";
import { Skeleton } from "@/components/ui/Skeleton";
import { ErrorState } from "@/components/ui/States";
import { AddressChip } from "@/components/ui/Identity";
import { StateBadge, CategoryChip, ModerationBadge, NetworkChip } from "@/components/campaign/badges";
import { DonatePanel } from "@/components/campaign/DonatePanel";
import { ProposalPanel } from "@/components/campaign/ProposalPanel";
import { CampaignUpdates } from "@/components/campaign/CampaignUpdates";
import { DonationsList } from "@/components/campaign/DonationsList";
import { ReportDialog } from "@/components/campaign/ReportDialog";
import { useCampaign, qk } from "@/hooks/queries";
import { useCampaignRealtime } from "@/hooks/useCampaignRealtime";
import { errorCode, errorMessage } from "@/lib/api";
import { addressUrl, fallbackCover, formatDate, mediaUrl } from "@/lib/format";
import { chainNameFor } from "@/lib/constants";
import type { CampaignDetail as Campaign } from "@/lib/types";

export function CampaignDetail() {
  const { address = "" } = useParams();
  const qc = useQueryClient();
  const { data: campaign, isLoading, isError, error, refetch } = useCampaign(address);

  // Live pushes patch the cached detail in place.
  useCampaignRealtime(campaign?.address, {
    onFunding: (u) => {
      qc.setQueryData<Campaign>(qk.campaign(address), (prev) => (prev ? { ...prev, ...u } : prev));
      // Reaching the target auto-activates the campaign on-chain. Funding pushes can race the state
      // change (or carry a pre-activation snapshot), so refetch the authoritative state — otherwise a
      // stale FUNDING sticks and hides ACTIVE-gated creator actions like "create proposal".
      try {
        if (BigInt(u.fundedAmount || "0") >= BigInt(u.fundingTarget || "0"))
          qc.invalidateQueries({ queryKey: qk.campaign(address) });
      } catch {
        /* non-numeric payload — ignore */
      }
    },
    onState: (u) => {
      qc.setQueryData<Campaign>(qk.campaign(address), (prev) => (prev ? { ...prev, ...u } : prev));
      // A state transition is authoritative and rare — refetch to be certain the UI gates match.
      qc.invalidateQueries({ queryKey: qk.campaign(address) });
    },
    onVote: () => qc.invalidateQueries({ queryKey: qk.currentProposal(address) }),
  });

  // Self-heal a stale FUNDING state with no incoming event: if the cache still says FUNDING but the
  // target is already met, the campaign has auto-activated on-chain — refetch once to pull the
  // authoritative ACTIVE state so the creator's "create proposal" form appears without a manual reload.
  const healedRef = useRef(false);
  useEffect(() => {
    if (!campaign || healedRef.current) return;
    let funded = false;
    try {
      funded = BigInt(campaign.fundedAmount || "0") >= BigInt(campaign.fundingTarget || "0");
    } catch {
      /* ignore */
    }
    if (campaign.state === "FUNDING" && funded) {
      healedRef.current = true; // guard: refetch at most once (avoid a loop on backend lag)
      refetch();
    }
  }, [campaign, refetch]);

  if (isLoading) return <DetailSkeleton />;

  if (isError) {
    const notFound = errorCode(error) === "CAMPAIGN_NOT_FOUND" || errorCode(error) === "NOT_FOUND";
    return (
      <Container className="py-16">
        <BackLink />
        <ErrorState
          message={notFound ? "Không tìm thấy chiến dịch này." : errorMessage(error)}
          onRetry={notFound ? undefined : () => refetch()}
          className="mt-6"
        />
      </Container>
    );
  }
  if (!campaign) return null;

  const banned = campaign.moderationStatus === "BANNED";

  return (
    <Container className="py-8 sm:py-10">
      <BackLink />

      <div className="mt-6 grid gap-8 lg:grid-cols-[1.7fr_1fr] lg:gap-10">
        {/* Main column */}
        <div className="min-w-0">
          <Gallery images={campaign.images} title={campaign.title} seed={campaign.address ?? campaign.id} />

          <div className="mt-6 flex flex-wrap items-center gap-2">
            <CategoryChip code={campaign.category} />
            <StateBadge state={campaign.state} />
            <ModerationBadge status={campaign.moderationStatus} />
            <NetworkChip chainId={campaign.chainId} />
            <span className="ml-auto inline-flex items-center gap-1.5 text-xs text-muted">
              <Broadcast size={13} weight="bold" className="text-accent" /> Trực tiếp
            </span>
          </div>

          <h1 className="mt-4 text-3xl font-semibold leading-tight tracking-tight text-fg sm:text-4xl">
            {campaign.title}
          </h1>

          <div className="mt-4 flex flex-wrap items-center gap-x-6 gap-y-2 text-sm text-muted">
            <span className="inline-flex items-center gap-2">
              bởi{" "}
              <Link to={`/users/${campaign.creatorWalletAddress}`} className="hover:text-fg">
                <AddressChip address={campaign.creatorWalletAddress} />
              </Link>
            </span>
          </div>

          {banned && (
            <div className="mt-6 rounded-2xl border border-danger/30 bg-danger-soft p-4 text-sm text-danger">
              Chiến dịch này đã bị người kiểm duyệt ẩn vì vi phạm quy định nền tảng.
            </div>
          )}

          {/* Story */}
          <section className="mt-8">
            <h2 className="text-lg font-semibold tracking-tight text-fg">Về chiến dịch này</h2>
            <div className="mt-3 whitespace-pre-line leading-relaxed text-muted [overflow-wrap:anywhere]">
              {campaign.description || "Chủ chiến dịch chưa thêm mô tả."}
            </div>
          </section>

          {/* Dates */}
          <section className="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3">
            <MetaItem icon={Calendar} label="Phát hành" value={formatDate(campaign.publishedAt ?? campaign.startAt)} />
            <MetaItem icon={Clock} label="Hạn gây quỹ" value={formatDate(campaign.endAt)} />
            {campaign.spendingDeadline && (
              <MetaItem icon={Clock} label="Hạn chi tiêu" value={formatDate(campaign.spendingDeadline)} />
            )}
          </section>

          {/* Proposal (renders nothing when there's no current proposal) */}
          <div className="mt-8">
            <ProposalPanel campaign={campaign} />
          </div>

          {/* Activity / blog updates */}
          <div className="mt-8">
            <CampaignUpdates campaign={campaign} />
          </div>

          {/* Donations */}
          <section className="mt-8">
            <h2 className="mb-1 text-lg font-semibold tracking-tight text-fg">
              Người ủng hộ{" "}
              <span className="font-mono text-base font-normal text-muted tnum">
                ({campaign.donorCount})
              </span>
            </h2>
            {campaign.address && (
              <DonationsList address={campaign.address} chainId={campaign.chainId} />
            )}
          </section>
        </div>

        {/* Sidebar */}
        <aside className="space-y-4 self-start lg:sticky lg:top-20 lg:min-w-[20rem]">
          {campaign.address ? (
            <DonatePanel campaign={campaign} />
          ) : (
            <Card>
              <CardBody>
                <p className="text-sm text-muted">
                  Chiến dịch này chưa lên on-chain. Việc quyên góp sẽ mở khi chiến dịch được phát hành.
                </p>
              </CardBody>
            </Card>
          )}

          <Card>
            <CardBody className="space-y-3 text-sm">
              {campaign.address && (
                <a
                  href={addressUrl(campaign.address, campaign.chainId)}
                  target="_blank"
                  rel="noreferrer"
                  className="flex items-center justify-between text-muted transition-colors hover:text-fg"
                >
                  <span>Smart contract chiến dịch</span>
                  <span className="inline-flex items-center gap-1 font-mono text-xs">
                    Xem <ArrowSquareOutIcon size={12} weight="bold" />
                  </span>
                </a>
              )}
              {campaign.chainId > 0 && (
                <div className="flex items-center justify-between">
                  <span className="text-muted">Mạng lưới</span>
                  <span className="font-medium text-xs text-fg">{chainNameFor(campaign.chainId)}</span>
                </div>
              )}
              <div className="flex items-center justify-between">
                <span className="text-muted">Trạng thái on-chain</span>
                <span className="font-mono text-xs text-fg">{campaign.chainState}</span>
              </div>
              <div className="border-t border-line pt-3">
                <ReportDialog address={campaign.address ?? campaign.id} />
              </div>
            </CardBody>
          </Card>
        </aside>
      </div>
    </Container>
  );
}

function Gallery({ images, title, seed }: { images: string[]; title: string; seed: string }) {
  const resolved = images.map((i) => mediaUrl(i)).filter((x): x is string => !!x);
  const list = resolved.length ? resolved : [fallbackCover(seed, 1200, 750)];
  const [active, setActive] = useState(0);
  const current = list[Math.min(active, list.length - 1)];

  return (
    <div>
      <div className="overflow-hidden rounded-2xl border border-line bg-surface-2">
        <img src={current} alt={title} className="aspect-[16/10] size-full object-cover" />
      </div>
      {list.length > 1 && (
        <div className="mt-3 flex gap-2 overflow-x-auto pb-1 scrollbar-thin">
          {list.map((src, i) => (
            <button
              key={src + i}
              onClick={() => setActive(i)}
              className={`size-16 shrink-0 overflow-hidden rounded-xl border-2 transition-colors ${
                i === active ? "border-accent" : "border-transparent opacity-70 hover:opacity-100"
              }`}
            >
              <img src={src} alt="" className="size-full object-cover" />
            </button>
          ))}
        </div>
      )}
    </div>
  );
}

function MetaItem({
  icon: Icon,
  label,
  value,
}: {
  icon: typeof Clock;
  label: string;
  value: string;
}) {
  return (
    <div className="rounded-xl border border-line bg-surface p-3">
      <p className="flex items-center gap-1.5 text-xs text-muted">
        <Icon size={13} weight="bold" /> {label}
      </p>
      <p className="mt-1 text-sm font-medium text-fg">{value}</p>
    </div>
  );
}

function BackLink() {
  return (
    <Link
      to="/explore"
      className="inline-flex items-center gap-1.5 text-sm font-medium text-muted transition-colors hover:text-fg"
    >
      <CaretLeftIcon size={15} weight="bold" /> Tất cả chiến dịch
    </Link>
  );
}

function DetailSkeleton() {
  return (
    <Container className="py-10">
      <Skeleton className="h-4 w-28" />
      <div className="mt-6 grid gap-8 lg:grid-cols-[1.7fr_1fr]">
        <div>
          <Skeleton className="aspect-[16/10] w-full rounded-2xl" />
          <Skeleton className="mt-6 h-6 w-24" />
          <Skeleton className="mt-4 h-9 w-3/4" />
          <Skeleton className="mt-6 h-4 w-full" />
          <Skeleton className="mt-2 h-4 w-full" />
          <Skeleton className="mt-2 h-4 w-2/3" />
        </div>
        <Skeleton className="h-80 w-full rounded-2xl" />
      </div>
    </Container>
  );
}
