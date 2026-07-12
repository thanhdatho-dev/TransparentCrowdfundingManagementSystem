import { useState } from "react";
import { useNavigate } from "react-router-dom";
import { useAccount } from "wagmi";
import { ArrowRight, Coins, Warning } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { Card, CardBody } from "@/components/ui/Card";
import { Button } from "@/components/ui/Button";
import { Input, Textarea, Select } from "@/components/ui/Field";
import { MediaUpload } from "@/components/media/MediaUpload";
import { CategoryChip } from "@/components/campaign/badges";
import { Progress } from "@/components/ui/Progress";
import { useToast } from "@/components/ui/Toast";
import { useUsdtBalance } from "@/hooks/useUsdtBalance";
import { Creator } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { toBaseUnits, fallbackCover, formatUsdt, usdt, mediaUrl } from "@/lib/format";
import { CATEGORIES, CHAIN_ID, SUPPORTED_CHAIN_IDS, chainNameFor } from "@/lib/constants";

// The platform pulls a 5% deposit fee (of the funding target) at publish. So the largest goal a
// creator can back is balance / 5% = balance × 20. Keep this in lockstep with DEPOSIT_FEE on-chain
// and the API-side guard in CreateDraftCommandHandler.
const DEPOSIT_FEE_PCT = 5n;
const maxGoalFor = (balanceBase: string) => (BigInt(balanceBase) * 100n) / DEPOSIT_FEE_PCT;

// Contract MIN_FUNDING_TARGET = 100 USDT (6 decimals). Enforced at draft time so a goal that could
// never publish is rejected up front (mirrors CreateDraftCommandValidator).
const MIN_GOAL_BASE = 100n * 1_000_000n;

interface FormState {
  title: string;
  description: string;
  category: string;
  fundingTarget: string;
  endAt: string;
  imageUrls: string[];
  chainId: number;
}

const EMPTY: FormState = {
  title: "",
  description: "",
  category: "",
  fundingTarget: "",
  endAt: "",
  imageUrls: [],
  chainId: CHAIN_ID,
};

// Default the deadline picker to ~30 days out, formatted for datetime-local.
function defaultDeadline(): string {
  const d = new Date(Date.now() + 30 * 86_400_000);
  const pad = (n: number) => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

export function CreateCampaign() {
  const navigate = useNavigate();
  const toast = useToast();
  const { address } = useAccount();
  const [form, setForm] = useState<FormState>({ ...EMPTY, endAt: defaultDeadline() });
  const [errors, setErrors] = useState<Partial<Record<keyof FormState, string>>>({});
  const [submitting, setSubmitting] = useState(false);

  // Read the creator's USDT balance on the chosen network — the deposit fee is pulled there.
  const { balance, isLoading: balanceLoading } = useUsdtBalance(address, form.chainId);
  const maxGoalBase = balance != null ? maxGoalFor(balance) : null;
  // Wallet connected but the balance read hasn't resolved (flaky public RPC / still loading): we can't
  // compute the max locally, so the API-side guard is what enforces it on save.
  const balanceUnknown = !!address && balance == null;

  // Parse the entered goal to base units; null when empty/malformed (a separate rule flags that).
  const targetBase = (() => {
    try {
      const v = BigInt(toBaseUnits(form.fundingTarget || "0"));
      return v > 0n ? v : null;
    } catch {
      return null;
    }
  })();

  // Below the contract minimum (100 USDT) → block regardless of balance.
  const belowMin = targetBase != null && targetBase < MIN_GOAL_BASE;
  // Over the ceiling their balance can cover the 5% deposit for → block submit.
  const exceedsBalance = maxGoalBase != null && targetBase != null && targetBase > maxGoalBase;

  const set = <K extends keyof FormState>(key: K, value: FormState[K]) => {
    setForm((f) => ({ ...f, [key]: value }));
    setErrors((e) => ({ ...e, [key]: undefined }));
  };

  const validate = (): boolean => {
    const e: Partial<Record<keyof FormState, string>> = {};
    if (form.title.trim().length < 5) e.title = "Đặt tiêu đề rõ ràng cho chiến dịch (từ 5 ký tự).";
    if (form.description.trim().length < 40)
      e.description = "Kể câu chuyện với ít nhất 40 ký tự.";
    if (!form.category) e.category = "Chọn một danh mục.";
    try {
      const t = BigInt(toBaseUnits(form.fundingTarget || "0"));
      if (t <= 0n) e.fundingTarget = "Đặt mục tiêu gây quỹ lớn hơn 0.";
      else if (t < MIN_GOAL_BASE) e.fundingTarget = "Mục tiêu gây quỹ tối thiểu là 100 USDT.";
      else if (exceedsBalance)
        e.fundingTarget = `Vượt quá khả năng ký quỹ. Tối đa ${usdt(maxGoalBase!.toString())} với số dư hiện tại.`;
    } catch {
      e.fundingTarget = "Nhập số tiền hợp lệ.";
    }
    if (!form.endAt) e.endAt = "Chọn hạn gây quỹ.";
    else if (new Date(form.endAt).getTime() <= Date.now()) e.endAt = "Hạn gây quỹ phải ở tương lai.";
    setErrors(e);
    return Object.keys(e).length === 0;
  };

  const submit = async () => {
    if (!validate()) return;
    setSubmitting(true);
    try {
      const detail = await Creator.createDraft({
        title: form.title.trim(),
        description: form.description.trim(),
        category: form.category,
        fundingTarget: toBaseUnits(form.fundingTarget),
        endAt: new Date(form.endAt).toISOString(),
        imageUrls: form.imageUrls,
        chainId: form.chainId,
      });
      toast.success("Đã lưu bản nháp", "Hãy xem lại rồi gửi duyệt.");
      navigate(`/creator/draft/${detail.id}`);
    } catch (e) {
      toast.error("Không thể lưu bản nháp", errorMessage(e));
    } finally {
      setSubmitting(false);
    }
  };

  const cover = form.imageUrls[0]
    ? mediaUrl(form.imageUrls[0])
    : fallbackCover(form.title || "new-campaign");
  const targetDisplay = (() => {
    try {
      return formatUsdt(toBaseUnits(form.fundingTarget || "0"));
    } catch {
      return "0";
    }
  })();

  return (
    <Container className="py-10 sm:py-12">
      <header className="max-w-2xl">
        <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-4xl">
          Tạo chiến dịch
        </h1>
        <p className="mt-3 leading-relaxed text-muted">
          Lưu bản nháp ngay, chỉnh sửa tự do, rồi gửi duyệt. Không có gì lên on-chain cho đến khi bạn
          tự phát hành.
        </p>
      </header>

      <div className="mt-8 grid gap-8 lg:grid-cols-[1.5fr_1fr]">
        {/* Form */}
        <form
          className="space-y-5"
          onSubmit={(e) => {
            e.preventDefault();
            submit();
          }}
        >
          <Input
            label="Tiêu đề chiến dịch"
            required
            placeholder="ví dụ: Xây lại căn nhà cho gia đình Almeida"
            value={form.title}
            onChange={(e) => set("title", e.target.value)}
            error={errors.title}
            maxLength={120}
          />

          <Textarea
            label="Kể câu chuyện"
            required
            rows={7}
            placeholder="Chiến dịch này dành cho ai, chuyện gì đã xảy ra, và số tiền sẽ giúp được gì. Hãy cụ thể và chân thật."
            value={form.description}
            onChange={(e) => set("description", e.target.value)}
            error={errors.description}
            helper="Người ủng hộ sẽ quyên góp nhiều hơn khi họ hiểu rõ hoàn cảnh."
          />

          <div className="grid gap-5 sm:grid-cols-2">
            <Select
              label="Danh mục"
              required
              value={form.category}
              onChange={(e) => set("category", e.target.value)}
              error={errors.category}
            >
              <option value="" disabled>
                Chọn mục đích
              </option>
              {CATEGORIES.map((c) => (
                <option key={c.code} value={c.code}>
                  {c.label}
                </option>
              ))}
            </Select>

            <Input
              label="Mục tiêu gây quỹ"
              required
              inputMode="decimal"
              placeholder="5000"
              suffix="USDT"
              value={form.fundingTarget}
              onChange={(e) => set("fundingTarget", e.target.value)}
              error={errors.fundingTarget}
            />
          </div>

          {/* Funding-goal guidance: minimum 100 USDT, and the max the creator's balance can back
              (5% deposit is pulled at publish). Falls back to a note when the balance can't be read. */}
          {belowMin ? (
            <div className="-mt-2 flex items-start gap-1.5 rounded-xl bg-danger-soft px-3 py-2 text-xs text-danger">
              <Warning size={14} weight="fill" className="mt-0.5 shrink-0" />
              <span>Mục tiêu gây quỹ tối thiểu là <span className="font-medium">100 USDT</span>.</span>
            </div>
          ) : balance != null && maxGoalBase != null ? (
            <div
              className={`-mt-2 flex items-start gap-1.5 rounded-xl px-3 py-2 text-xs ${
                exceedsBalance ? "bg-danger-soft text-danger" : "bg-surface-2 text-muted"
              }`}
            >
              {exceedsBalance ? (
                <Warning size={14} weight="fill" className="mt-0.5 shrink-0" />
              ) : (
                <Coins size={14} weight="bold" className="mt-0.5 shrink-0" />
              )}
              <span>
                Số dư của bạn <span className="font-medium text-fg">{usdt(balance)}</span> — mỗi chiến dịch
                cần ký quỹ 5% mục tiêu, nên bạn có thể đặt mục tiêu tối đa{" "}
                <span className="font-medium text-fg">{usdt(maxGoalBase.toString())}</span>.
                {exceedsBalance && " Hãy giảm mục tiêu hoặc nạp thêm USDT."}
              </span>
            </div>
          ) : balanceUnknown ? (
            <div className="-mt-2 flex items-start gap-1.5 rounded-xl bg-surface-2 px-3 py-2 text-xs text-muted">
              <Coins size={14} weight="bold" className="mt-0.5 shrink-0" />
              <span>
                {balanceLoading
                  ? "Đang đọc số dư ví để tính mục tiêu tối đa…"
                  : "Chưa đọc được số dư ví. Hệ thống vẫn sẽ kiểm tra khả năng ký quỹ 5% khi bạn lưu bản nháp."}
              </span>
            </div>
          ) : null}

          <Input
            label="Hạn gây quỹ"
            required
            type="datetime-local"
            value={form.endAt}
            onChange={(e) => set("endAt", e.target.value)}
            error={errors.endAt}
          />

          <Select
            label="Mạng lưới nhận quyên góp"
            required
            value={String(form.chainId)}
            onChange={(e) => set("chainId", Number(e.target.value))}
            helper="Mạng blockchain nơi chiến dịch sẽ nhận USDT khi phát hành. Người ủng hộ quyên góp bằng USDT trên mạng này."
          >
            {SUPPORTED_CHAIN_IDS.map((id) => (
              <option key={id} value={id}>
                {chainNameFor(id)}
              </option>
            ))}
          </Select>

          <div>
            <p className="mb-2 text-sm font-medium text-fg">Hình ảnh</p>
            <MediaUpload urls={form.imageUrls} onChange={(urls) => set("imageUrls", urls)} />
          </div>

          <div className="flex justify-end gap-3 pt-2">
            <Button type="submit" loading={submitting} disabled={exceedsBalance || belowMin}>
              Lưu bản nháp <ArrowRight size={17} weight="bold" />
            </Button>
          </div>
        </form>

        {/* Live preview */}
        <aside className="lg:sticky lg:top-20 lg:self-start">
          <p className="mb-3 text-sm font-medium text-muted">Xem trước</p>
          <Card className="overflow-hidden">
            <div className="aspect-[16/10] overflow-hidden bg-surface-2">
              <img src={cover ?? undefined} alt="" className="size-full object-cover" />
            </div>
            <CardBody>
              <CategoryChip code={form.category || "medical"} />
              <h3 className="mt-3 line-clamp-2 font-semibold leading-snug tracking-tight text-fg">
                {form.title || "Tiêu đề chiến dịch của bạn"}
              </h3>
              <Progress value={0} className="mt-4" />
              <div className="mt-2.5 flex items-baseline justify-between">
                <span className="font-mono text-sm text-muted tnum">0 USDT</span>
                <span className="font-mono text-sm text-fg tnum">mục tiêu {targetDisplay}</span>
              </div>
            </CardBody>
          </Card>
        </aside>
      </div>
    </Container>
  );
}
