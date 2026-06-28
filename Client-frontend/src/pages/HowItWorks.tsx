import {
  Wallet,
  HandHeart,
  UsersThree,
  ArrowsClockwise,
  PencilSimpleLine,
  SealCheck,
  RocketLaunch,
  ChartPieSlice,
  type Icon,
} from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { ButtonLink } from "@/components/ui/Button";
import { PLATFORM_FEE_PCT, PROPOSAL_MAX_PCT, PROPOSAL_MIN_PCT } from "@/lib/constants";

interface Step {
  icon: Icon;
  title: string;
  body: string;
}

const DONOR_STEPS: Step[] = [
  {
    icon: Wallet,
    title: "Kết nối và xác minh",
    body: "Đăng nhập bằng ví của bạn qua một chữ ký miễn phí. Không cần mật khẩu, không cần email để quyên góp.",
  },
  {
    icon: HandHeart,
    title: "Quyên góp bằng USDT",
    body: "Cho phép chi tiêu một lần, rồi quyên góp. Tiền của bạn chuyển thẳng vào smart contract của chiến dịch, không bao giờ qua chúng tôi.",
  },
  {
    icon: UsersThree,
    title: "Bỏ phiếu cho việc chi tiêu",
    body: "Khi đã đạt mục tiêu, chủ chiến dịch đề xuất cách chi tiêu. Người ủng hộ bỏ phiếu với trọng số theo số tiền đã quyên góp.",
  },
  {
    icon: ArrowsClockwise,
    title: "Được bảo vệ bằng hoàn tiền",
    body: "Nếu chiến dịch không đạt mục tiêu, hết hạn hoặc bị cấm, bạn có thể rút lại phần số dư còn lại của mình.",
  },
];

const CREATOR_STEPS: Step[] = [
  {
    icon: PencilSimpleLine,
    title: "Soạn chiến dịch của bạn",
    body: "Viết câu chuyện, đặt mục tiêu USDT và hạn chót, thêm hình ảnh. Lưu và chỉnh sửa thoải mái.",
  },
  {
    icon: SealCheck,
    title: "Được xác minh",
    body: "Xác nhận email và gửi duyệt. Một người thật sẽ kiểm tra mọi chiến dịch trước khi nó hoạt động.",
  },
  {
    icon: RocketLaunch,
    title: "Phát hành on-chain",
    body: `Cho phép chi tiêu khoản phí nền tảng ${PLATFORM_FEE_PCT}% và phát hành. Chiến dịch của bạn sẽ triển khai smart contract riêng và mở để gây quỹ.`,
  },
  {
    icon: ChartPieSlice,
    title: "Chi tiêu theo đề xuất",
    body: `Rút ${PROPOSAL_MIN_PCT}-${PROPOSAL_MAX_PCT}% mỗi lần yêu cầu. Người ủng hộ phê duyệt từng lần giải ngân trước khi tiền được mở khóa.`,
  },
];

export function HowItWorks() {
  return (
    <div className="py-12 sm:py-16">
      <Container className="max-w-3xl">
        <h1 className="text-3xl font-semibold tracking-tight text-fg sm:text-5xl sm:leading-[1.05]">
          Quyên góp bạn có thể xác minh, chi tiêu do người ủng hộ kiểm soát.
        </h1>
        <p className="mt-5 text-lg leading-relaxed text-muted">
          Cairn là một giao thức không giữ tiền hộ. Mỗi khoản quyên góp nằm trong smart contract
          riêng của chiến dịch, và những người đã gây quỹ là người quyết định cách giải ngân số tiền đó.
        </p>
        <div className="mt-7 flex flex-wrap gap-3">
          <ButtonLink to="/explore">Khám phá chiến dịch</ButtonLink>
          <ButtonLink to="/creator/new" variant="secondary">
            Bắt đầu chiến dịch
          </ButtonLink>
        </div>
      </Container>

      {/* Donor timeline */}
      <Container className="mt-20">
        <h2 className="text-2xl font-semibold tracking-tight text-fg">Dành cho người ủng hộ</h2>
        <ol className="mt-8 grid gap-px overflow-hidden rounded-2xl border border-line bg-line sm:grid-cols-2 lg:grid-cols-4">
          {DONOR_STEPS.map((s, i) => (
            <li key={s.title} className="flex flex-col bg-surface p-6">
              <div className="mb-4 flex items-center gap-3">
                <span className="grid size-10 place-items-center rounded-xl bg-accent-soft text-accent-soft-fg">
                  <s.icon size={20} weight="duotone" />
                </span>
                <span className="font-mono text-sm text-faint tnum">0{i + 1}</span>
              </div>
              <h3 className="font-semibold text-fg">{s.title}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-muted">{s.body}</p>
            </li>
          ))}
        </ol>
      </Container>

      {/* Governance explainer — distinct layout family (callout band) */}
      <Container className="mt-20">
        <div className="overflow-hidden rounded-3xl border border-line bg-surface">
          <div className="grid gap-8 p-8 sm:p-12 lg:grid-cols-2 lg:items-center">
            <div>
              <h2 className="text-2xl font-semibold tracking-tight text-fg sm:text-3xl">
                Người ủng hộ quản lý tiền, không phải chúng tôi
              </h2>
              <p className="mt-4 leading-relaxed text-muted">
                Một chiến dịch đã đạt mục tiêu không thể chi tiêu tùy ý. Chủ chiến dịch mở một đề xuất
                cho một phần số tiền kèm theo kế hoạch công khai. Người ủng hộ bỏ phiếu với trọng số
                bằng đúng số tiền đã đóng góp. Nếu đạt ngưỡng biểu quyết, tiền sẽ được giải ngân. Nếu
                không, tiền vẫn bị khóa.
              </p>
              <p className="mt-4 leading-relaxed text-muted">
                Điều này buộc chủ chiến dịch phải chịu trách nhiệm cho mọi lần giải ngân, và cho người
                ủng hộ một tiếng nói thực sự ngay cả sau khi đã quyên góp.
              </p>
            </div>
            <dl className="grid grid-cols-2 gap-4">
              <Stat value={`${PROPOSAL_MIN_PCT}-${PROPOSAL_MAX_PCT}%`} label="Giải ngân mỗi đề xuất" />
              <Stat value="1:1" label="Trọng số phiếu trên mỗi USDT quyên góp" />
              <Stat value="On-chain" label="Mọi khoản quyên góp và chi tiêu" />
              <Stat value="Hoàn tiền" label="Nếu chiến dịch không đạt mục tiêu" />
            </dl>
          </div>
        </div>
      </Container>

      {/* Creator path */}
      <Container className="mt-20">
        <h2 className="text-2xl font-semibold tracking-tight text-fg">Dành cho chủ chiến dịch</h2>
        <div className="mt-8 grid gap-4 sm:grid-cols-2">
          {CREATOR_STEPS.map((s, i) => (
            <div key={s.title} className="flex gap-4 rounded-2xl border border-line bg-surface p-6">
              <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-surface-2 font-mono text-sm font-semibold text-accent-text tnum">
                {i + 1}
              </span>
              <div>
                <h3 className="font-semibold text-fg">{s.title}</h3>
                <p className="mt-1.5 text-sm leading-relaxed text-muted">{s.body}</p>
              </div>
            </div>
          ))}
        </div>
      </Container>

      <Container className="mt-20">
        <div className="flex flex-col items-center gap-5 rounded-3xl bg-accent-soft px-6 py-14 text-center">
          <h2 className="max-w-xl text-2xl font-semibold tracking-tight text-accent-soft-fg sm:text-3xl">
            Sẵn sàng quyên góp, hay gây quỹ?
          </h2>
          <div className="flex flex-wrap justify-center gap-3">
            <ButtonLink to="/explore">Khám phá chiến dịch</ButtonLink>
            <ButtonLink to="/creator/new" variant="secondary">
              Bắt đầu chiến dịch
            </ButtonLink>
          </div>
        </div>
      </Container>
    </div>
  );
}

function Stat({ value, label }: { value: string; label: string }) {
  return (
    <div className="rounded-2xl bg-surface-2 p-5">
      <dt className="font-mono text-xl font-semibold tracking-tight text-fg">{value}</dt>
      <dd className="mt-1 text-sm text-muted">{label}</dd>
    </div>
  );
}
