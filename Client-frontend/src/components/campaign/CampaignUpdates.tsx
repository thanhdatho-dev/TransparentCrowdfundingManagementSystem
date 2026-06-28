import { useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { Megaphone, PaperPlaneTilt } from "@phosphor-icons/react";
import type { CampaignDetail } from "@/lib/types";
import { Creator } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { isAddressEqual, formatDateTime } from "@/lib/format";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { useCampaignUpdates, qk } from "@/hooks/queries";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Skeleton } from "@/components/ui/Skeleton";
import { Markdown } from "@/components/ui/Markdown";
import { MarkdownEditor } from "@/components/ui/MarkdownEditor";

export function CampaignUpdates({ campaign }: { campaign: CampaignDetail }) {
  const address = campaign.address;
  const { address: wallet, status } = useAuth();
  const isCreator = status === "authenticated" && isAddressEqual(wallet, campaign.creatorWalletAddress);
  const { data, isLoading } = useCampaignUpdates(address ?? undefined);
  const items = data?.items ?? [];

  if (!address) return null;

  return (
    <section>
      <div className="mb-3 flex items-center gap-2">
        <Megaphone size={18} weight="duotone" className="text-accent" />
        <h2 className="text-lg font-semibold tracking-tight text-fg">Cập nhật</h2>
        {data && <span className="font-mono text-sm text-muted tnum">({data.total})</span>}
      </div>

      {isCreator && <PostUpdate address={address} />}

      {isLoading ? (
        <div className="mt-3 space-y-3">
          <Skeleton className="h-20 w-full rounded-2xl" />
        </div>
      ) : items.length === 0 ? (
        <p className="mt-3 text-sm text-muted">Chưa có cập nhật nào.</p>
      ) : (
        <div className="mt-3 space-y-3">
          {items.map((u) => (
            <Card key={u.id}>
              <CardBody>
                <div className="flex items-center justify-between gap-3">
                  <h3 className="font-medium text-fg">{u.title}</h3>
                  <span className="shrink-0 text-xs text-faint">{formatDateTime(u.createdAt)}</span>
                </div>
                <div className="mt-2">
                  <Markdown>{u.body}</Markdown>
                </div>
              </CardBody>
            </Card>
          ))}
        </div>
      )}
    </section>
  );
}

function PostUpdate({ address }: { address: string }) {
  const toast = useToast();
  const qc = useQueryClient();
  const [open, setOpen] = useState(false);
  const [title, setTitle] = useState("");
  const [body, setBody] = useState("");
  const [busy, setBusy] = useState(false);

  const submit = async () => {
    if (title.trim().length < 3 || body.trim().length < 3) {
      toast.error("Hãy thêm tiêu đề và nội dung", "Cả hai trường đều bắt buộc.");
      return;
    }
    setBusy(true);
    try {
      await Creator.publishUpdate(address, { title: title.trim(), body: body.trim() });
      setTitle("");
      setBody("");
      setOpen(false);
      qc.invalidateQueries({ queryKey: qk.updates(address, 1) });
      toast.success("Đã đăng cập nhật", "Những người ủng hộ của bạn đã được thông báo.");
    } catch (e) {
      toast.error("Không thể đăng cập nhật", errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  if (!open) {
    return (
      <Button variant="secondary" onClick={() => setOpen(true)} className="mt-1">
        <Megaphone size={16} weight="bold" /> Đăng cập nhật
      </Button>
    );
  }

  return (
    <Card className="mt-1">
      <CardBody className="space-y-3">
        <input
          value={title}
          onChange={(e) => setTitle(e.target.value)}
          placeholder="Tiêu đề cập nhật"
          className="w-full rounded-xl border border-line bg-bg px-3 py-2 text-sm text-fg outline-none focus:border-line-strong"
        />
        <MarkdownEditor
          value={body}
          onChange={setBody}
          rows={5}
          placeholder="Chia sẻ tiến độ với những người ủng hộ của bạn… (hỗ trợ định dạng + hình ảnh)"
        />
        <p className="text-xs text-muted">Đăng bài sẽ thông báo cho tất cả những ai đã quyên góp cho chiến dịch này.</p>
        <div className="flex justify-end gap-2">
          <Button variant="ghost" size="sm" onClick={() => setOpen(false)}>
            Hủy
          </Button>
          <Button size="sm" onClick={submit} loading={busy}>
            <PaperPlaneTilt size={15} weight="bold" /> Phát hành
          </Button>
        </div>
      </CardBody>
    </Card>
  );
}
