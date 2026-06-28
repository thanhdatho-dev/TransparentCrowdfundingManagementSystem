import {
  Wallet,
  Globe,
  GasPump,
  SignIn,
  Coins,
  HandHeart,
  UsersThree,
  ArrowsClockwise,
  PencilSimpleLine,
  SealCheck,
  RocketLaunch,
  ChartPieSlice,
  ShieldCheck,
  Question,
  type Icon,
} from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { ButtonLink } from "@/components/ui/Button";
import {
  CHAIN_NAME,
  PLATFORM_FEE_PCT,
  PROPOSAL_MIN_PCT,
  PROPOSAL_MAX_PCT,
} from "@/lib/constants";

interface Prep {
  icon: Icon;
  title: string;
  body: string;
}

const PREP: Prep[] = [
  {
    icon: Wallet,
    title: "Cài đặt ví MetaMask",
    body: "Cài tiện ích MetaMask cho trình duyệt (hoặc ứng dụng di động) và tạo một ví. Đây là nơi bạn ký giao dịch và giữ USDT của mình — Cairn không bao giờ giữ tiền hộ bạn.",
  },
  {
    icon: Globe,
    title: `Chọn đúng mạng lưới`,
    body: "Mỗi chiến dịch hoạt động trên một mạng testnet (Sepolia hoặc Polygon Amoy). Khi bạn quyên góp, dApp sẽ tự nhắc MetaMask chuyển sang đúng mạng của chiến dịch đó — chỉ cần bấm xác nhận.",
  },
  {
    icon: GasPump,
    title: "Có một ít phí gas",
    body: "Mỗi giao dịch on-chain cần một khoản phí gas rất nhỏ (ETH thử nghiệm trên Sepolia, hoặc POL thử nghiệm trên Amoy). Bạn có thể xin miễn phí từ các faucet testnet công khai.",
  },
];

interface Step {
  icon: Icon;
  title: string;
  body: string;
}

const DONOR_STEPS: Step[] = [
  {
    icon: SignIn,
    title: "Kết nối và đăng nhập",
    body: 'Bấm "Kết nối ví" ở góc trên, chọn MetaMask rồi ký vào thông điệp đăng nhập. Chữ ký này miễn phí (không tốn gas) và chỉ để xác minh bạn là chủ ví — không cấp quyền tiêu tiền.',
  },
  {
    icon: Coins,
    title: "Nhận USDT thử nghiệm",
    body: 'Vào một chiến dịch bất kỳ, ở khung quyên góp bấm "Cần USDT thử nghiệm? Lấy ngay" để nhận USDT miễn phí về ví. Đợi khoảng 15 giây để giao dịch xác nhận, số dư sẽ tự cập nhật.',
  },
  {
    icon: HandHeart,
    title: "Quyên góp",
    body: "Nhập số tiền và bấm quyên góp. Lần đầu bạn sẽ ký 2 giao dịch: một để cho phép smart contract chi tiêu USDT, một để chuyển tiền. Tiền chuyển thẳng vào contract của chiến dịch.",
  },
  {
    icon: UsersThree,
    title: "Bỏ phiếu cho đề xuất chi tiêu",
    body: "Khi chiến dịch đạt mục tiêu, chủ chiến dịch mở các đề xuất giải ngân. Là người đã quyên góp, bạn bỏ phiếu với trọng số bằng đúng số tiền mình đã đóng. Đề xuất chỉ được giải ngân nếu đủ phiếu thuận.",
  },
  {
    icon: ArrowsClockwise,
    title: "Rút hoàn tiền khi cần",
    body: "Nếu chiến dịch không đạt mục tiêu, hết hạn hoặc bị cấm, vào trang chiến dịch để rút lại phần số dư còn lại tương ứng với phần đóng góp của bạn.",
  },
];

const CREATOR_STEPS: Step[] = [
  {
    icon: PencilSimpleLine,
    title: "Soạn bản nháp",
    body: 'Bấm "Tạo chiến dịch", viết câu chuyện, đặt mục tiêu USDT cùng hạn chót, thêm hình ảnh và tài liệu minh chứng. Bạn có thể lưu nháp và chỉnh sửa thoải mái trước khi gửi.',
  },
  {
    icon: SealCheck,
    title: "Xác minh email & gửi duyệt",
    body: "Xác nhận email của bạn, sau đó gửi chiến dịch để duyệt. Mỗi chiến dịch được một người thật kiểm tra trước khi cho phép hoạt động on-chain.",
  },
  {
    icon: RocketLaunch,
    title: "Phát hành on-chain",
    body: `Khi được duyệt, bạn cho phép thu khoản phí nền tảng ${PLATFORM_FEE_PCT}% rồi phát hành. Hệ thống sẽ triển khai một smart contract riêng cho chiến dịch và mở để gây quỹ.`,
  },
  {
    icon: ChartPieSlice,
    title: "Đề xuất giải ngân",
    body: `Sau khi đạt mục tiêu, mở đề xuất rút ${PROPOSAL_MIN_PCT}–${PROPOSAL_MAX_PCT}% mỗi lần kèm kế hoạch sử dụng công khai. Người ủng hộ bỏ phiếu duyệt từng lần trước khi tiền được mở khóa.`,
  },
];

interface Faq {
  q: string;
  a: string;
}

const FAQS: Faq[] = [
  {
    q: "Cairn có giữ tiền của tôi không?",
    a: "Không. Cairn là giao thức không giữ tiền hộ (non-custodial). Mỗi khoản quyên góp nằm trong smart contract riêng của từng chiến dịch, và chỉ được giải ngân khi người ủng hộ bỏ phiếu thông qua đề xuất. Cairn không bao giờ nắm giữ hay điều khiển số tiền của bạn.",
  },
  {
    q: "Tại sao quyên góp lại cần ký 2 lần?",
    a: "Theo chuẩn token ERC-20, lần ký đầu là cho phép (approve) smart contract được phép chi tiêu một lượng USDT của bạn; lần thứ hai mới thực sự chuyển tiền. Những lần quyên góp sau trong cùng hạn mức đã cho phép sẽ chỉ cần một bước.",
  },
  {
    q: "Phí và chi phí gồm những gì?",
    a: `Có hai loại: phí nền tảng ${PLATFORM_FEE_PCT}% (thu một lần khi chủ chiến dịch phát hành on-chain), và phí gas của mạng lưới cho mỗi giao dịch. Phí gas trả cho mạng blockchain chứ không phải cho Cairn. Trên testnet, cả USDT lẫn phí gas đều là tài sản thử nghiệm, không có giá trị thực.`,
  },
  {
    q: "USDT thử nghiệm có phải tiền thật không?",
    a: `Không. Cairn đang chạy trên testnet (${CHAIN_NAME} và Polygon Amoy). USDT ở đây là token thử nghiệm do faucet phát miễn phí, dùng để trải nghiệm đầy đủ luồng quyên góp mà không tốn tiền thật.`,
  },
  {
    q: "Tôi quyên góp xong có lấy lại được không?",
    a: "Có, trong các trường hợp bảo vệ người ủng hộ: nếu chiến dịch không đạt mục tiêu, hết hạn hoặc bị cấm, bạn có thể rút lại phần số dư còn lại của mình. Khi tiền đã được giải ngân qua một đề xuất được cộng đồng bỏ phiếu thông qua thì phần đó không thể hoàn lại.",
  },
  {
    q: "Vì sao MetaMask yêu cầu tôi đổi mạng?",
    a: "Vì mỗi chiến dịch sống trên một mạng cụ thể. Để giao dịch của bạn đến đúng smart contract, ví phải đang ở cùng mạng với chiến dịch. dApp sẽ tự phát hiện và nhắc bạn chuyển mạng khi cần — chỉ việc bấm xác nhận trong MetaMask.",
  },
  {
    q: "Giao dịch của tôi bị lỗi/thất bại thì sao?",
    a: "Giao dịch on-chain có thể thất bại do thiếu phí gas, số dư USDT không đủ, hoặc chiến dịch đã đổi trạng thái. Bạn không mất tiền quyên góp khi giao dịch thất bại (chỉ tốn một ít gas). Hãy kiểm tra số dư, đúng mạng lưới rồi thử lại.",
  },
];

export function Guide() {
  return (
    <div className="py-12 sm:py-16">
      <Container className="max-w-3xl">
        <span className="text-sm font-medium text-accent-text">Hướng dẫn sử dụng</span>
        <h1 className="mt-3 text-3xl font-semibold tracking-tight text-fg sm:text-5xl sm:leading-[1.05]">
          Bắt đầu với Cairn trong vài bước
        </h1>
        <p className="mt-5 text-lg leading-relaxed text-muted">
          Hướng dẫn thao tác từng bước để quyên góp, bỏ phiếu và gây quỹ trên Cairn — kèm những câu
          hỏi thường gặp. Mọi thứ chạy trên testnet nên bạn có thể trải nghiệm trọn vẹn mà không tốn
          tiền thật.
        </p>
        <div className="mt-7 flex flex-wrap gap-3">
          <ButtonLink to="/explore">Khám phá chiến dịch</ButtonLink>
          <ButtonLink to="/how-it-works" variant="secondary">
            Tìm hiểu cách hoạt động
          </ButtonLink>
        </div>
      </Container>

      {/* Preparation */}
      <Container className="mt-20">
        <h2 className="text-2xl font-semibold tracking-tight text-fg">Cần chuẩn bị gì</h2>
        <div className="mt-8 grid gap-4 sm:grid-cols-3">
          {PREP.map((p) => (
            <div key={p.title} className="flex flex-col rounded-2xl border border-line bg-surface p-6">
              <span className="mb-4 grid size-10 place-items-center rounded-xl bg-accent-soft text-accent-soft-fg">
                <p.icon size={20} weight="duotone" />
              </span>
              <h3 className="font-semibold text-fg">{p.title}</h3>
              <p className="mt-1.5 text-sm leading-relaxed text-muted">{p.body}</p>
            </div>
          ))}
        </div>
      </Container>

      {/* Donor steps */}
      <Container className="mt-20">
        <h2 className="text-2xl font-semibold tracking-tight text-fg">Dành cho người ủng hộ</h2>
        <ol className="mt-8 space-y-3">
          {DONOR_STEPS.map((s, i) => (
            <li
              key={s.title}
              className="flex gap-4 rounded-2xl border border-line bg-surface p-6"
            >
              <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-accent-soft text-accent-soft-fg">
                <s.icon size={20} weight="duotone" />
              </span>
              <div>
                <div className="flex items-center gap-2">
                  <span className="font-mono text-xs text-faint tnum">Bước {i + 1}</span>
                  <h3 className="font-semibold text-fg">{s.title}</h3>
                </div>
                <p className="mt-1.5 text-sm leading-relaxed text-muted">{s.body}</p>
              </div>
            </li>
          ))}
        </ol>
      </Container>

      {/* Creator steps */}
      <Container className="mt-20">
        <h2 className="text-2xl font-semibold tracking-tight text-fg">Dành cho người gây quỹ</h2>
        <ol className="mt-8 grid gap-4 sm:grid-cols-2">
          {CREATOR_STEPS.map((s, i) => (
            <li key={s.title} className="flex gap-4 rounded-2xl border border-line bg-surface p-6">
              <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-surface-2 font-mono text-sm font-semibold text-accent-text tnum">
                {i + 1}
              </span>
              <div>
                <h3 className="font-semibold text-fg">{s.title}</h3>
                <p className="mt-1.5 text-sm leading-relaxed text-muted">{s.body}</p>
              </div>
            </li>
          ))}
        </ol>
      </Container>

      {/* Safety note */}
      <Container className="mt-20">
        <div className="flex gap-4 rounded-3xl border border-line bg-surface p-8 sm:p-10">
          <span className="hidden size-12 shrink-0 place-items-center rounded-2xl bg-accent-soft text-accent-soft-fg sm:grid">
            <ShieldCheck size={24} weight="duotone" />
          </span>
          <div>
            <h2 className="text-xl font-semibold tracking-tight text-fg">An toàn cho bạn</h2>
            <p className="mt-3 leading-relaxed text-muted">
              Cairn không bao giờ hỏi khóa bí mật hay cụm từ khôi phục (seed phrase) của bạn — không
              ai nên hỏi điều đó. Mọi thao tác chuyển tiền đều cần bạn tự ký trong MetaMask, và bạn
              luôn thấy rõ số tiền trước khi xác nhận. Mỗi khoản quyên góp và mỗi lần giải ngân đều
              công khai, có thể kiểm chứng on-chain.
            </p>
          </div>
        </div>
      </Container>

      {/* FAQ */}
      <Container className="mt-20 max-w-3xl">
        <h2 className="text-2xl font-semibold tracking-tight text-fg">Câu hỏi thường gặp</h2>
        <div className="mt-8 divide-y divide-line overflow-hidden rounded-2xl border border-line bg-surface">
          {FAQS.map((f) => (
            <details key={f.q} className="group">
              <summary className="flex cursor-pointer list-none items-center gap-3 p-5 font-medium text-fg [&::-webkit-details-marker]:hidden">
                <Question
                  size={18}
                  weight="bold"
                  className="shrink-0 text-accent-text"
                />
                <span className="flex-1">{f.q}</span>
                <span className="text-muted transition-transform group-open:rotate-45">+</span>
              </summary>
              <p className="px-5 pb-5 pl-[3.25rem] text-sm leading-relaxed text-muted">{f.a}</p>
            </details>
          ))}
        </div>
      </Container>

      {/* CTA */}
      <Container className="mt-20">
        <div className="flex flex-col items-center gap-5 rounded-3xl bg-accent-soft px-6 py-14 text-center">
          <h2 className="max-w-xl text-2xl font-semibold tracking-tight text-accent-soft-fg sm:text-3xl">
            Sẵn sàng thử? Khám phá các chiến dịch đang gây quỹ.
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
