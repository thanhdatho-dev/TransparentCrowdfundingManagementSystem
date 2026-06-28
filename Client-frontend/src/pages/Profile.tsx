import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useQueryClient } from "@tanstack/react-query";
import { PencilSimple, HandHeart, Megaphone, ThumbsUp, ArrowSquareOut } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Input, Textarea } from "@/components/ui/Field";
import { Modal } from "@/components/ui/Modal";
import { Avatar, CopyButton } from "@/components/ui/Identity";
import { Skeleton } from "@/components/ui/Skeleton";
import { EmptyState, ErrorState, Loading } from "@/components/ui/States";
import { Pagination } from "@/components/ui/Pagination";
import { CampaignCard } from "@/components/campaign/CampaignCard";
import { useUser, useUserCampaigns, useUserDonations } from "@/hooks/queries";
import { Accounts } from "@/lib/endpoints";
import { useQuery } from "@tanstack/react-query";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { errorMessage } from "@/lib/api";
import { formatUsdt, isAddressEqual, shortAddress, timeUntil, txUrl, usdt } from "@/lib/format";
import { cn } from "@/lib/cn";
import type { UserAccount } from "@/lib/types";

type Tab = "campaigns" | "donations" | "votes";

export function Profile() {
  const { address = "" } = useParams();
  const { address: myAddress, status } = useAuth();
  const { data: user, isLoading, isError, error, refetch } = useUser(address);
  const [tab, setTab] = useState<Tab>("donations");

  const isMe = status === "authenticated" && isAddressEqual(myAddress, address);

  if (isLoading) return <Loading label="Đang tải hồ sơ" />;
  if (isError) {
    return (
      <Container className="py-16">
        <ErrorState message={errorMessage(error)} onRetry={() => refetch()} />
      </Container>
    );
  }
  if (!user) return null;

  const name = [user.firstName, user.lastName].filter(Boolean).join(" ");

  return (
    <Container className="py-10 sm:py-12">
      {/* Header */}
      <div className="flex flex-col gap-5 sm:flex-row sm:items-start sm:justify-between">
        <div className="flex items-start gap-4">
          <Avatar address={user.walletAddress} src={user.avatarUrl} size={72} className="shrink-0" />
          <div className="min-w-0">
            {name ? (
              <h1 className="text-2xl font-semibold tracking-tight text-fg">{name}</h1>
            ) : (
              <h1 className="font-mono text-xl font-semibold text-fg">
                {shortAddress(user.walletAddress, 6, 6)}
              </h1>
            )}
            <div className="mt-1 flex items-center gap-2 font-mono text-sm text-muted">
              {shortAddress(user.walletAddress)}
              <CopyButton value={user.walletAddress} label="Sao chép địa chỉ" />
            </div>
            {user.bio && <p className="mt-3 max-w-prose text-sm leading-relaxed text-muted">{user.bio}</p>}
          </div>
        </div>
        {isMe && <EditProfile user={user} onSaved={() => refetch()} />}
      </div>

      {/* Stats */}
      <div className="mt-8 grid grid-cols-3 gap-3 sm:max-w-lg">
        <StatCard label="Đã quyên góp cho" value={String(user.campaignsDonatedCount)} />
        <StatCard label="Đã tạo" value={String(user.campaignsCreatedCount)} />
        <StatCard label="Tổng đã quyên góp" value={`${formatUsdt(user.totalDonated, { compact: true })}`} mono />
      </div>

      {/* Tabs */}
      <div className="mt-10 flex gap-1 border-b border-line">
        <TabButton active={tab === "donations"} onClick={() => setTab("donations")} icon={HandHeart}>
          Quyên góp
        </TabButton>
        <TabButton active={tab === "campaigns"} onClick={() => setTab("campaigns")} icon={Megaphone}>
          Chiến dịch
        </TabButton>
        <TabButton active={tab === "votes"} onClick={() => setTab("votes")} icon={ThumbsUp}>
          Phiếu bầu
        </TabButton>
      </div>

      <div className="mt-8">
        {tab === "donations" && <DonationsTab address={address} />}
        {tab === "campaigns" && <CampaignsTab address={address} />}
        {tab === "votes" && <VotesTab address={address} />}
      </div>
    </Container>
  );
}

function StatCard({ label, value, mono }: { label: string; value: string; mono?: boolean }) {
  return (
    <Card>
      <div className="p-4">
        <p className={cn("text-xl font-semibold tracking-tight text-fg", mono && "font-mono tnum")}>
          {value}
        </p>
        <p className="mt-0.5 text-xs text-muted">{label}</p>
      </div>
    </Card>
  );
}

function TabButton({
  active,
  onClick,
  icon: Icon,
  children,
}: {
  active: boolean;
  onClick: () => void;
  icon: typeof HandHeart;
  children: React.ReactNode;
}) {
  return (
    <button
      onClick={onClick}
      className={cn(
        "-mb-px inline-flex items-center gap-1.5 border-b-2 px-3 py-2.5 text-sm font-medium transition-colors",
        active
          ? "border-accent text-fg"
          : "border-transparent text-muted hover:text-fg",
      )}
    >
      <Icon size={16} weight="bold" /> {children}
    </button>
  );
}

function DonationsTab({ address }: { address: string }) {
  const [page, setPage] = useState(1);
  const { data, isLoading } = useUserDonations(address, page);
  const items = data?.items ?? [];

  if (isLoading) return <RowsSkeleton />;
  if (items.length === 0)
    return <EmptyState icon={HandHeart} title="Chưa có khoản quyên góp nào" description="Các chiến dịch bạn đã ủng hộ sẽ hiển thị ở đây." />;

  return (
    <>
      <Card>
        <ul className="divide-y divide-line">
          {items.map((d) => (
            <li key={d.id} className="flex items-center justify-between gap-3 px-5 py-3.5">
              <div className="min-w-0">
                {/* Client-side nav: a hard <a> reload tore down the in-memory token + wallet
                    connection, which surfaced as being logged out of the session. */}
                <Link
                  to={`/campaigns/${d.campaignAddress}`}
                  className="font-mono text-sm text-fg hover:text-accent-text"
                >
                  {shortAddress(d.campaignAddress)}
                </Link>
                <p className="text-xs text-muted">{timeUntil(d.donatedAt)}</p>
              </div>
              <span className="font-mono text-sm font-medium text-fg tnum">{usdt(d.amount)}</span>
            </li>
          ))}
        </ul>
      </Card>
      <Pagination page={page} totalPages={data?.totalPages ?? 1} onChange={setPage} className="mt-6" />
    </>
  );
}

function CampaignsTab({ address }: { address: string }) {
  const [page, setPage] = useState(1);
  const { data, isLoading } = useUserCampaigns(address, page);
  const items = data?.items ?? [];

  if (isLoading) return <RowsSkeleton />;
  if (items.length === 0)
    return <EmptyState icon={Megaphone} title="Chưa có chiến dịch nào" description="Các chiến dịch ví này đã tạo sẽ hiển thị ở đây." />;

  return (
    <>
      <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
        {items.map((c) => (
          <CampaignCard key={c.id} c={c} />
        ))}
      </div>
      <Pagination page={page} totalPages={data?.totalPages ?? 1} onChange={setPage} className="mt-8" />
    </>
  );
}

function VotesTab({ address }: { address: string }) {
  const [page, setPage] = useState(1);
  const { data, isLoading } = useQuery({
    queryKey: ["user-votes", address, page],
    queryFn: () => Accounts.userVotes(address, page),
  });
  const items = data?.items ?? [];

  if (isLoading) return <RowsSkeleton />;
  if (items.length === 0)
    return <EmptyState icon={ThumbsUp} title="Chưa có phiếu bầu nào" description="Các phiếu biểu quyết sẽ hiển thị ở đây sau khi được bỏ." />;

  return (
    <>
      <Card>
        <ul className="divide-y divide-line">
          {items.map((v) => (
            <li key={`${v.proposalId}-${v.txHash}`} className="flex items-center justify-between gap-3 px-5 py-3.5">
              <div className="flex items-center gap-2.5">
                <span
                  className={cn(
                    "rounded-full px-2 py-0.5 text-xs font-medium",
                    v.isFor ? "bg-accent-soft text-accent-soft-fg" : "bg-danger-soft text-danger",
                  )}
                >
                  {v.isFor ? "Tán thành" : "Phản đối"}
                </span>
                <span className="text-sm text-muted">{timeUntil(v.votedAt)}</span>
              </div>
              <div className="flex items-center gap-3">
                <span className="font-mono text-sm text-fg tnum">{formatUsdt(v.weight)} trọng số</span>
                <a
                  href={txUrl(v.txHash, v.chainId)}
                  target="_blank"
                  rel="noreferrer"
                  className="text-faint hover:text-accent-text"
                >
                  <ArrowSquareOut size={14} weight="bold" />
                </a>
              </div>
            </li>
          ))}
        </ul>
      </Card>
      <Pagination page={page} totalPages={data?.totalPages ?? 1} onChange={setPage} className="mt-6" />
    </>
  );
}

function RowsSkeleton() {
  return (
    <div className="space-y-3">
      {Array.from({ length: 4 }).map((_, i) => (
        <Skeleton key={i} className="h-14 w-full rounded-2xl" />
      ))}
    </div>
  );
}

function EditProfile({ user, onSaved }: { user: UserAccount; onSaved: () => void }) {
  const toast = useToast();
  const qc = useQueryClient();
  const [open, setOpen] = useState(false);
  const [saving, setSaving] = useState(false);
  const [form, setForm] = useState({
    firstName: user.firstName ?? "",
    lastName: user.lastName ?? "",
    avatarUrl: user.avatarUrl ?? "",
    bio: user.bio ?? "",
  });

  const save = async () => {
    setSaving(true);
    try {
      await Accounts.updateMe(form);
      qc.invalidateQueries({ queryKey: ["user", user.walletAddress] });
      toast.success("Đã cập nhật hồ sơ");
      onSaved();
      setOpen(false);
    } catch (e) {
      toast.error("Không thể lưu", errorMessage(e));
    } finally {
      setSaving(false);
    }
  };

  return (
    <>
      <Button variant="secondary" size="sm" onClick={() => setOpen(true)}>
        <PencilSimple size={16} weight="bold" /> Chỉnh sửa hồ sơ
      </Button>
      <Modal open={open} onClose={() => setOpen(false)} title="Chỉnh sửa hồ sơ">
        <div className="space-y-4">
          <div className="grid grid-cols-2 gap-3">
            <Input
              label="Tên"
              value={form.firstName}
              onChange={(e) => setForm({ ...form, firstName: e.target.value })}
            />
            <Input
              label="Họ"
              value={form.lastName}
              onChange={(e) => setForm({ ...form, lastName: e.target.value })}
            />
          </div>
          <Input
            label="URL ảnh đại diện"
            placeholder="https://..."
            value={form.avatarUrl}
            onChange={(e) => setForm({ ...form, avatarUrl: e.target.value })}
          />
          <Textarea
            label="Tiểu sử"
            rows={3}
            value={form.bio}
            onChange={(e) => setForm({ ...form, bio: e.target.value })}
          />
        </div>
        <div className="mt-5 flex gap-3">
          <Button variant="secondary" fullWidth onClick={() => setOpen(false)}>
            Hủy
          </Button>
          <Button fullWidth loading={saving} onClick={save}>
            Lưu thay đổi
          </Button>
        </div>
      </Modal>
    </>
  );
}
