import { useState } from "react";
import { Flag } from "@phosphor-icons/react";
import { Actions } from "@/lib/endpoints";
import { errorMessage, errorCode } from "@/lib/api";
import { uploadFiles } from "@/lib/media";
import { useAuth } from "@/auth/AuthProvider";
import { useToast } from "@/components/ui/Toast";
import { Modal } from "@/components/ui/Modal";
import { Button } from "@/components/ui/Button";
import { Textarea } from "@/components/ui/Field";
import { DocumentUpload } from "@/components/media/DocumentUpload";

/** Donor-gated report flow. Server checks isDonor on-chain. */
export function ReportDialog({ address }: { address: string }) {
  const { status } = useAuth();
  const toast = useToast();
  const [open, setOpen] = useState(false);
  const [reason, setReason] = useState("");
  const [files, setFiles] = useState<File[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  if (status !== "authenticated") return null;

  const submit = async () => {
    if (reason.trim().length < 10) {
      setError("Vui lòng mô tả vấn đề bằng ít nhất 10 ký tự.");
      return;
    }
    setSubmitting(true);
    setError(null);
    try {
      // Pin evidence to IPFS only now — when the report is actually being submitted.
      const documents = files.length ? (await uploadFiles(files)).map((r) => r.url) : [];
      await Actions.report(address, reason.trim(), documents);
      toast.success("Đã gửi báo cáo", "Người kiểm duyệt sẽ xem xét chiến dịch này.");
      setOpen(false);
      setReason("");
      setFiles([]);
    } catch (e) {
      if (errorCode(e) === "FORBIDDEN") {
        setError("Chỉ người đã quyên góp cho chiến dịch này mới có thể báo cáo.");
      } else {
        setError(errorMessage(e));
      }
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <>
      <button
        onClick={() => setOpen(true)}
        className="inline-flex items-center gap-1.5 text-sm text-muted transition-colors hover:text-danger"
      >
        <Flag size={15} weight="bold" /> Báo cáo chiến dịch
      </button>

      <Modal open={open} onClose={() => setOpen(false)} title="Báo cáo chiến dịch này">
        <p className="mb-4 text-sm text-muted">
          Cho chúng tôi biết điều gì bất ổn. Báo cáo sẽ được người kiểm duyệt xem xét. Chỉ người đã quyên góp mới có thể báo cáo.
        </p>
        <Textarea
          label="Vấn đề là gì?"
          placeholder="Mô tả vấn đề của chiến dịch này..."
          value={reason}
          onChange={(e) => {
            setReason(e.target.value);
            setError(null);
          }}
          error={error}
          rows={4}
        />
        <div className="mt-4">
          <p className="mb-2 text-sm font-medium text-fg">Ảnh hoặc tài liệu minh chứng (tùy chọn)</p>
          <DocumentUpload files={files} onChange={setFiles} disabled={submitting} />
        </div>
        <div className="mt-5 flex gap-3">
          <Button variant="secondary" fullWidth onClick={() => setOpen(false)}>
            Hủy
          </Button>
          <Button variant="danger" fullWidth loading={submitting} onClick={submit}>
            Gửi báo cáo
          </Button>
        </div>
      </Modal>
    </>
  );
}
