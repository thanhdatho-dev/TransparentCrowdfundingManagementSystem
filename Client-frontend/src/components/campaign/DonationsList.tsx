import { useState } from "react";
import { ArrowSquareOut, HandHeart, ShieldCheck } from "@phosphor-icons/react";
import { useDonations } from "@/hooks/queries";
import { addressUrl, formatUsdt, isTxHash, shortAddress, timeUntil, txUrl } from "@/lib/format";
import { Avatar } from "@/components/ui/Identity";
import { Skeleton } from "@/components/ui/Skeleton";
import { EmptyState } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";

export function DonationsList({ address, chainId }: { address: string; chainId: number }) {
  const [page, setPage] = useState(1);
  const { data, isLoading } = useDonations(address, page);
  const items = data?.items ?? [];

  if (isLoading) {
    return (
      <ul className="divide-y divide-line">
        {Array.from({ length: 4 }).map((_, i) => (
          <li key={i} className="flex items-center gap-3 py-3.5">
            <Skeleton className="size-9 rounded-full" />
            <div className="flex-1 space-y-1.5">
              <Skeleton className="h-3.5 w-32" />
              <Skeleton className="h-3 w-20" />
            </div>
            <Skeleton className="h-4 w-16" />
          </li>
        ))}
      </ul>
    );
  }

  if (items.length === 0) {
    return (
      <EmptyState
        icon={HandHeart}
        title="Chưa có quyên góp nào"
        description="Hãy là người đầu tiên ủng hộ chiến dịch này."
        className="py-12"
      />
    );
  }

  return (
    <div>
      <ul className="divide-y divide-line">
        {items.map((d) => (
          <li key={d.id} className="flex items-center gap-3 py-3.5">
            <Avatar address={d.donorWalletAddress} size={36} />
            <div className="min-w-0 flex-1">
              <p className="font-mono text-sm text-fg">{shortAddress(d.donorWalletAddress)}</p>
              <p className="text-xs text-muted">{timeUntil(d.donatedAt)}</p>
            </div>
            <div className="text-right">
              <p className="font-mono text-sm font-medium text-fg tnum">
                {formatUsdt(d.amount)} <span className="text-muted">USDT</span>
              </p>
              {isTxHash(d.txHash) ? (
                <a
                  href={txUrl(d.txHash, chainId)}
                  target="_blank"
                  rel="noreferrer"
                  className="inline-flex items-center gap-1 text-xs text-faint transition-colors hover:text-accent-text"
                >
                  Xem giao dịch <ArrowSquareOut size={11} weight="bold" />
                </a>
              ) : (
                // Backfilled from on-chain state by the reconciler — confirmed, but its exact tx hash
                // isn't event-indexed yet (the reconciler reads it via a view call, which can't return
                // the original tx). Until the hash lands, link to the campaign's on-chain address page
                // so the donation is still verifiable on the explorer instead of a dead label.
                <a
                  href={addressUrl(address, chainId)}
                  target="_blank"
                  rel="noreferrer"
                  className="inline-flex items-center gap-1 text-xs text-faint transition-colors hover:text-accent-text"
                  title="Đã xác nhận on-chain. Liên kết giao dịch chính xác sẽ hiện khi bộ lập chỉ mục bắt kịp."
                >
                  Xem on-chain <ShieldCheck size={11} weight="bold" />
                </a>
              )}
            </div>
          </li>
        ))}
      </ul>
      <Pagination
        page={page}
        totalPages={data?.totalPages ?? 1}
        onChange={setPage}
        className="mt-6"
      />
    </div>
  );
}
