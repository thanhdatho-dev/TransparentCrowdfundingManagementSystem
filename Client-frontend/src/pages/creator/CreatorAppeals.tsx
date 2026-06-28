import { useState } from "react";
import { Link } from "react-router-dom";
import { ShieldWarning, ClockCountdown, CheckCircle, XCircle, PaperPlaneTilt } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Textarea } from "@/components/ui/Field";
import { Loading, ErrorState, EmptyState } from "@/components/ui/States";
import { DocumentUpload } from "@/components/media/DocumentUpload";
import { useAppealCases } from "@/hooks/queries";
import { Creator } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { formatDateTime } from "@/lib/format";
import { useToast } from "@/components/ui/Toast";
import type { Appeal, AppealCase } from "@/lib/types";

export function CreatorAppeals() {
  const { data, isLoading, isError, error, refetch } = useAppealCases(true);

  return (
    <Container className="py-10 sm:py-12">
      <div>
        <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-4xl">Kháng nghị</h1>
        <p className="mt-2 text-muted">
          Khi một chiến dịch bị báo cáo và đưa vào kiểm duyệt, bạn có một khoảng thời gian giới hạn để kháng nghị —
          trình bày lý do và đính kèm tài liệu minh chứng làm bằng chứng.
        </p>
      </div>

      <div className="mt-8">
        {isError ? (
          <ErrorState message={errorMessage(error)} onRetry={() => refetch()} />
        ) : isLoading ? (
          <Loading label="Đang tải kháng nghị" />
        ) : !data || data.length === 0 ? (
          <EmptyState
            icon={ShieldWarning}
            title="Không có kháng nghị"
            description="Không có chiến dịch nào của bạn đang bị kiểm duyệt. Nếu có chiến dịch bị báo cáo, nó sẽ hiện ở đây để bạn phản hồi."
          />
        ) : (
          <div className="space-y-4">
            {data.map((c) => (
              <AppealCaseCard key={c.campaignId} c={c} onDone={() => refetch()} />
            ))}
          </div>
        )}
      </div>
    </Container>
  );
}

function AppealCaseCard({ c, onDone }: { c: AppealCase; onDone: () => void }) {
  const title = c.campaignTitle || "Chiến dịch của bạn";
  const link = c.campaignAddress ? `/campaigns/${c.campaignAddress}` : null;

  return (
    <Card>
      <CardBody>
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div className="min-w-0">
            <h2 className="truncate text-lg font-semibold text-fg">{title}</h2>
            {link ? (
              <Link to={link} className="text-sm text-accent-text hover:underline">
                Xem chiến dịch
              </Link>
            ) : null}
          </div>
          {c.appealDeadline && (
            <div className="flex items-center gap-1.5 rounded-lg bg-warn-soft px-2.5 py-1 text-xs font-medium text-warn">
              <ClockCountdown size={14} weight="duotone" />
              Hạn {formatDateTime(c.appealDeadline)}
            </div>
          )}
        </div>

        {c.canAppeal ? (
          <>
            {c.appeal && <PriorOutcome appeal={c.appeal} />}
            <AppealForm address={c.campaignAddress} onDone={onDone} />
          </>
        ) : c.appeal ? (
          <SubmittedAppeal c={c} />
        ) : (
          <p className="mt-4 rounded-xl bg-surface-2 p-3 text-sm text-muted">
            Thời hạn kháng nghị cho chiến dịch này đã đóng.
          </p>
        )}
      </CardBody>
    </Card>
  );
}

// Shown above the form when the window was re-opened after a prior decision.
function PriorOutcome({ appeal }: { appeal: Appeal }) {
  if (appeal.status !== "ACCEPTED" && appeal.status !== "REJECTED") return null;
  return (
    <div className="mt-4 flex items-start gap-2 rounded-xl bg-surface-2 p-3 text-sm text-muted">
      <ClockCountdown size={16} weight="duotone" className="mt-0.5 shrink-0" />
      <span>
        Một kháng nghị trước đó đã {appeal.status === "ACCEPTED" ? "được chấp nhận" : "bị từ chối"} vào{" "}
        {formatDateTime(appeal.createdAt)}. Chiến dịch này lại bị báo cáo — hãy gửi kháng nghị mới bên dưới.
      </span>
    </div>
  );
}

function SubmittedAppeal({ c }: { c: AppealCase }) {
  const a = c.appeal!;
  const tone =
    a.status === "ACCEPTED"
      ? { Icon: CheckCircle, cls: "text-accent", label: "Đã chấp nhận" }
      : a.status === "REJECTED"
        ? { Icon: XCircle, cls: "text-danger", label: "Bị từ chối" }
        : { Icon: ClockCountdown, cls: "text-warn", label: "Đã gửi — đang chờ duyệt" };

  return (
    <div className="mt-4 space-y-3">
      <div className={`flex items-center gap-1.5 text-sm font-medium ${tone.cls}`}>
        <tone.Icon size={17} weight="fill" /> {tone.label}
      </div>
      <div className="rounded-xl bg-surface-2 p-3">
        <p className="whitespace-pre-line text-sm text-fg [overflow-wrap:anywhere]">{a.content}</p>
        {a.documents.length > 0 && (
          <ul className="mt-3 space-y-1.5 border-t border-line pt-3">
            {a.documents.map((url) => (
              <li key={url}>
                <a
                  href={url}
                  target="_blank"
                  rel="noreferrer"
                  className="text-sm text-accent-text hover:underline [overflow-wrap:anywhere]"
                >
                  {url.substring(url.lastIndexOf("/") + 1) || url}
                </a>
              </li>
            ))}
          </ul>
        )}
      </div>
      <p className="text-xs text-muted">Đã gửi {formatDateTime(a.createdAt)}</p>
    </div>
  );
}

function AppealForm({ address, onDone }: { address: string | null; onDone: () => void }) {
  const toast = useToast();
  const [content, setContent] = useState("");
  const [documents, setDocuments] = useState<string[]>([]);
  const [submitting, setSubmitting] = useState(false);

  const submit = async () => {
    if (!address) {
      toast.error("Thiếu địa chỉ chiến dịch", "Chiến dịch này chưa được liên kết on-chain.");
      return;
    }
    if (content.trim().length === 0) {
      toast.error("Viết kháng nghị của bạn", "Hãy giải thích vì sao chiến dịch này nên được giữ phát hành.");
      return;
    }
    setSubmitting(true);
    try {
      await Creator.appeal(address, content.trim(), documents);
      toast.success("Đã gửi kháng nghị", "Quản trị viên sẽ xem xét trong thời gian sớm.");
      onDone();
    } catch (e) {
      toast.error("Không thể gửi kháng nghị", errorMessage(e));
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div className="mt-4 space-y-4">
      <Textarea
        label="Kháng nghị của bạn"
        rows={6}
        maxLength={4000}
        placeholder="Giải thích vì sao chiến dịch này là hợp lệ và nên được tiếp tục phát hành…"
        value={content}
        onChange={(e) => setContent(e.target.value)}
      />
      <div>
        <p className="mb-2 text-sm font-medium text-fg">Tài liệu minh chứng (tùy chọn)</p>
        <DocumentUpload urls={documents} onChange={setDocuments} disabled={submitting} />
      </div>
      <div className="flex justify-end">
        <Button loading={submitting} onClick={submit}>
          <PaperPlaneTilt size={17} weight="bold" /> Gửi kháng nghị
        </Button>
      </div>
    </div>
  );
}
