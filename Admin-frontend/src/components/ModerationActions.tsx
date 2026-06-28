import { useState } from "react";
import { Gavel, Prohibit, ArrowCounterClockwise, Megaphone } from "@phosphor-icons/react";
import { Button } from "@/components/ui/Button";
import { Modal } from "@/components/ui/Modal";
import { useToast } from "@/components/ui/Toast";
import { errorMessage } from "@/lib/api";
import {
  useBan,
  useInvalidateAdmin,
  useOpenAppeal,
  useSuspend,
  useUnsuspend,
} from "@/hooks/queries";

type Action = "open-appeal" | "suspend" | "unsuspend" | "ban";

/**
 * Moderation controls for one campaign, keyed by its on-chain address. Suspend/unsuspend
 * are web2-only (reversible hide/restore; funds untouched); ban is the terminal owner-signed
 * on-chain refund and is gated behind an explicit confirm. Disabled until the campaign has an address.
 */
export function ModerationActions({
  address,
  moderationStatus,
}: {
  address?: string | null;
  moderationStatus: string;
}) {
  const toast = useToast();
  const invalidate = useInvalidateAdmin();
  const [confirm, setConfirm] = useState<Action | null>(null);

  const openAppeal = useOpenAppeal();
  const suspend = useSuspend();
  const unsuspend = useUnsuspend();
  const ban = useBan();

  if (!address) {
    return (
      <p className="text-sm text-muted">
        Chưa có địa chỉ on-chain — kiểm duyệt chỉ áp dụng khi chiến dịch đã được phát hành.
      </p>
    );
  }

  const suspended = moderationStatus === "SUSPENDED";

  const run = async (action: Action) => {
    try {
      if (action === "open-appeal") {
        await openAppeal.mutateAsync(address);
        toast.success("Đã mở thời hạn kháng nghị (24h).");
      } else if (action === "suspend") {
        await suspend.mutateAsync(address);
        toast.success("Đã tạm ẩn chiến dịch.");
      } else if (action === "unsuspend") {
        await unsuspend.mutateAsync(address);
        toast.success("Đã khôi phục chiến dịch.");
      } else {
        const { txHash } = await ban.mutateAsync(address);
        toast.success(`Đã gửi giao dịch cấm: ${txHash.slice(0, 10)}…`);
      }
      invalidate();
    } catch (e) {
      toast.error(errorMessage(e));
    } finally {
      setConfirm(null);
    }
  };

  const busy =
    openAppeal.isPending || suspend.isPending || unsuspend.isPending || ban.isPending;

  return (
    <div className="flex flex-wrap items-center gap-2">
      <Button
        variant="secondary"
        size="sm"
        onClick={() => void run("open-appeal")}
        loading={openAppeal.isPending}
        disabled={busy && !openAppeal.isPending}
      >
        <Megaphone className="size-4" />
        Mở kháng nghị
      </Button>

      {suspended ? (
        <Button
          variant="secondary"
          size="sm"
          onClick={() => void run("unsuspend")}
          loading={unsuspend.isPending}
          disabled={busy && !unsuspend.isPending}
        >
          <ArrowCounterClockwise className="size-4" />
          Bỏ tạm ẩn
        </Button>
      ) : (
        <Button
          variant="secondary"
          size="sm"
          onClick={() => setConfirm("suspend")}
          disabled={busy}
        >
          <Prohibit className="size-4" />
          Tạm ẩn
        </Button>
      )}

      <Button variant="danger" size="sm" onClick={() => setConfirm("ban")} disabled={busy}>
        <Gavel className="size-4" />
        Cấm on-chain
      </Button>

      <Modal open={confirm === "suspend"} onClose={() => setConfirm(null)} title="Tạm ẩn chiến dịch này?">
        <p className="text-sm text-muted">
          Tạm ẩn sẽ ẩn chiến dịch khỏi trang công khai. Tiền quyên góp không bị ảnh hưởng. Bạn có thể bỏ tạm ẩn sau.
        </p>
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="ghost" size="sm" onClick={() => setConfirm(null)}>
            Hủy
          </Button>
          <Button variant="danger" size="sm" loading={suspend.isPending} onClick={() => void run("suspend")}>
            Tạm ẩn chiến dịch
          </Button>
        </div>
      </Modal>

      <Modal
        open={confirm === "ban"}
        onClose={() => setConfirm(null)}
        title="Cấm on-chain?"
      >
        <p className="text-sm text-muted">
          Thao tác này sẽ gửi giao dịch <span className="font-mono">banCampaign</span>{" "}
          được ký bởi chủ sở hữu. Nó chuyển tiền: người ủng hộ được hoàn tiền theo tỷ lệ và chủ chiến dịch mất khoản
          đặt cọc. Hành động này là vĩnh viễn và không thể hoàn tác.
        </p>
        <div className="mt-5 flex justify-end gap-2">
          <Button variant="ghost" size="sm" onClick={() => setConfirm(null)}>
            Hủy
          </Button>
          <Button
            variant="danger"
            size="sm"
            loading={ban.isPending}
            onClick={() => void run("ban")}
          >
            Cấm &amp; hoàn tiền
          </Button>
        </div>
      </Modal>
    </div>
  );
}
