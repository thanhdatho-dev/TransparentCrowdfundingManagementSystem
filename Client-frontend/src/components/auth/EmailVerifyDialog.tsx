import { useState } from "react";
import { useSignMessage } from "wagmi";
import { EnvelopeSimple } from "@phosphor-icons/react";
import { AuthEmail } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { Modal } from "@/components/ui/Modal";
import { Button } from "@/components/ui/Button";
import { Input } from "@/components/ui/Field";
import { normalizeWalletError } from "@/hooks/useTxRunner";

/**
 * Two-step email upgrade: request an OTP (gated by a wallet signature), then
 * confirm it. On success we re-check /auth/me + refresh the token so the verified
 * status updates immediately (no second wallet signature needed).
 */
export function EmailVerifyDialog({
  open,
  onClose,
  onVerified,
}: {
  open: boolean;
  onClose: () => void;
  onVerified: () => void;
}) {
  const { address, recheckSession } = useAuth();
  const { signMessageAsync } = useSignMessage();
  const toast = useToast();

  const [step, setStep] = useState<"email" | "otp">("email");
  const [email, setEmail] = useState("");
  const [otp, setOtp] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const reset = () => {
    setStep("email");
    setEmail("");
    setOtp("");
    setError(null);
  };

  const close = () => {
    reset();
    onClose();
  };

  const requestOtp = async () => {
    if (!address) return;
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
      setError("Nhập một địa chỉ email hợp lệ.");
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const message = `Cairn email verification\nWallet: ${address}\nEmail: ${email}`;
      const signature = await signMessageAsync({ message });
      await AuthEmail.requestOtp({ email, walletAddress: address, message, signature });
      setStep("otp");
      toast.success("Đã gửi mã", "Kiểm tra hộp thư của bạn để lấy mã gồm 6 chữ số.");
    } catch (e) {
      setError(normalizeWalletError(e) || errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  const confirm = async () => {
    if (!address) return;
    if (otp.trim().length < 4) {
      setError("Nhập mã từ email của bạn.");
      return;
    }
    setBusy(true);
    setError(null);
    try {
      await AuthEmail.confirm({ email, walletAddress: address, otp: otp.trim() });
      // Pull a fresh token + /auth/me so email_verified updates without re-login.
      await recheckSession();
      toast.success("Email đã xác minh", "Bây giờ bạn có thể tạo và gửi duyệt chiến dịch.");
      onVerified();
      close();
    } catch (e) {
      setError(errorMessage(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Modal open={open} onClose={close} title="Xác minh email của bạn">
      <div className="mb-5 flex items-center gap-3 rounded-2xl bg-accent-soft p-4 text-accent-soft-fg">
        <EnvelopeSimple size={22} weight="duotone" className="shrink-0" />
        <p className="text-sm">
          Gửi duyệt một chiến dịch yêu cầu email đã xác minh. Bạn vẫn ẩn danh với người ủng hộ.
        </p>
      </div>

      {step === "email" ? (
        <div className="space-y-4">
          <Input
            label="Địa chỉ email"
            type="email"
            placeholder="you@example.com"
            value={email}
            onChange={(e) => {
              setEmail(e.target.value);
              setError(null);
            }}
            error={error}
            helper="Bạn sẽ ký một thông điệp để chứng minh ví này là của bạn."
          />
          <Button fullWidth loading={busy} onClick={requestOtp}>
            Gửi mã xác minh
          </Button>
        </div>
      ) : (
        <div className="space-y-4">
          <Input
            label="Mã xác minh"
            inputMode="numeric"
            placeholder="123456"
            value={otp}
            onChange={(e) => {
              setOtp(e.target.value);
              setError(null);
            }}
            error={error}
            helper={`Đã gửi đến ${email}.`}
          />
          <div className="flex gap-3">
            <Button variant="secondary" onClick={() => setStep("email")}>
              Quay lại
            </Button>
            <Button fullWidth loading={busy} onClick={confirm}>
              Xác nhận email
            </Button>
          </div>
        </div>
      )}
    </Modal>
  );
}
