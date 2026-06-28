import { CheckCircle, XCircle, Wallet, ArrowSquareOut } from "@phosphor-icons/react";
import { Modal } from "@/components/ui/Modal";
import { Button } from "@/components/ui/Button";
import { Spinner } from "@/components/ui/States";
import { shortAddress, txUrl } from "@/lib/format";
import type { TxPhase } from "@/hooks/useTxRunner";

interface TxModalProps {
  open: boolean;
  onClose: () => void;
  phase: TxPhase;
  phaseLabel: string;
  /** What the user is signing (set per action; MetaMask itself can't show custom text). */
  description?: string | null;
  /** Confirmed transaction hash — drives the on-chain receipt link in the success state. */
  hash?: string | null;
  /** Chain the tx ran on — picks the right block explorer (Sepolia vs Amoy) for the receipt link. */
  chainId?: number | null;
  error: string | null;
  done: boolean;
  busy: boolean;
}

const WALLET_PHASES = new Set<TxPhase>(["approving", "signing"]);

export function TxModal({ open, onClose, phase, phaseLabel, description, hash, chainId, error, done, busy }: TxModalProps) {
  return (
    <Modal open={open} onClose={onClose} dismissable={!busy} title={done ? undefined : "Xác nhận giao dịch"}>
      {done ? (
        <div className="flex flex-col items-center py-4 text-center">
          <CheckCircle size={48} weight="fill" className="text-accent" />
          <h3 className="mt-4 text-lg font-semibold text-fg">Hoàn tất</h3>
          <p className="mt-1 text-sm text-muted">Giao dịch của bạn đã được xác nhận.</p>
          {hash && (
            <a
              href={txUrl(hash, chainId)}
              target="_blank"
              rel="noreferrer"
              className="mt-4 inline-flex items-center gap-2 rounded-xl bg-surface-2 px-3 py-2 font-mono text-xs text-accent-text hover:underline"
            >
              {shortAddress(hash, 10, 8)}
              <ArrowSquareOut size={14} weight="bold" />
            </a>
          )}
          <Button className="mt-6" fullWidth onClick={onClose}>
            Xong
          </Button>
        </div>
      ) : error ? (
        <div className="flex flex-col items-center py-4 text-center">
          <XCircle size={48} weight="fill" className="text-danger" />
          <h3 className="mt-4 text-lg font-semibold text-fg">Giao dịch thất bại</h3>
          <p className="mt-1 break-words text-sm text-muted">{error}</p>
          <Button className="mt-6" fullWidth variant="secondary" onClick={onClose}>
            Đóng
          </Button>
        </div>
      ) : (
        <div className="flex flex-col items-center py-4 text-center">
          {WALLET_PHASES.has(phase) ? (
            <span className="grid size-12 place-items-center rounded-2xl bg-accent-soft text-accent-soft-fg">
              <Wallet size={26} weight="duotone" />
            </span>
          ) : (
            <Spinner size={40} />
          )}
          <p className="mt-4 text-sm font-medium text-fg">{phaseLabel || "Đang chuẩn bị"}</p>
          {description && (
            <p className="mt-2 rounded-xl bg-surface-2 px-3 py-2 text-sm text-fg">{description}</p>
          )}
          {WALLET_PHASES.has(phase) && (
            <p className="mt-2 text-sm text-muted">Kiểm tra ví của bạn để phê duyệt.</p>
          )}
          <p className="mt-6 text-xs text-faint">Giữ cửa sổ này mở cho đến khi giao dịch được xác nhận.</p>
        </div>
      )}
    </Modal>
  );
}
