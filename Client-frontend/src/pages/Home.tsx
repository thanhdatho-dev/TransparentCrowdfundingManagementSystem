import { Link } from "react-router-dom";
import { motion, useReducedMotion } from "motion/react";
import {
  ArrowRight,
  ShieldCheck,
  UsersThree,
  Eye,
  LockKeyOpen,
} from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { ButtonLink } from "@/components/ui/Button";
import { CampaignCard } from "@/components/campaign/CampaignCard";
import { CampaignCardSkeleton } from "@/components/ui/Skeleton";
import { CATEGORY_ICON } from "@/components/campaign/badges";
import { useCampaigns, useCategories } from "@/hooks/queries";
import { CATEGORIES } from "@/lib/constants";
import { fallbackCover } from "@/lib/format";

export function Home() {
  return (
    <>
      <Hero />
      <LiveCampaigns />
      <ValueProps />
      <CategoryStrip />
      <ClosingCta />
    </>
  );
}

function Hero() {
  const reduce = useReducedMotion();
  const rise = (delay: number) =>
    reduce
      ? {}
      : {
          initial: { opacity: 0, y: 16 },
          animate: { opacity: 1, y: 0 },
          transition: { duration: 0.6, delay, ease: [0.16, 1, 0.3, 1] as const },
        };

  return (
    <Container className="grid items-center gap-10 pb-12 pt-16 sm:pt-20 lg:grid-cols-[1.05fr_1fr] lg:gap-14 lg:pb-20">
      <div>
        <motion.h1
          {...rise(0)}
          className="text-4xl font-semibold leading-[1.05] tracking-tight text-fg sm:text-5xl lg:text-6xl"
        >
          Gây quỹ cho điều ý nghĩa,
          <br />
          <span className="text-accent-text">được xác minh on-chain.</span>
        </motion.h1>
        <motion.p {...rise(0.08)} className="mt-5 max-w-md text-lg leading-relaxed text-muted">
          Ủng hộ các chiến dịch y tế, giáo dục và cứu trợ, nơi người ủng hộ duyệt từng lần giải ngân.
          Không có bên trung gian nào giữ tiền.
        </motion.p>
        <motion.div {...rise(0.16)} className="mt-8 flex flex-wrap gap-3">
          <ButtonLink to="/explore" size="lg">
            Khám phá chiến dịch <ArrowRight size={18} weight="bold" />
          </ButtonLink>
          <ButtonLink to="/how-it-works" size="lg" variant="secondary">
            Cách hoạt động
          </ButtonLink>
        </motion.div>
      </div>

      <motion.div
        {...(reduce
          ? {}
          : {
              initial: { opacity: 0, scale: 0.98 },
              animate: { opacity: 1, scale: 1 },
              transition: { duration: 0.7, ease: [0.16, 1, 0.3, 1] as const },
            })}
        className="relative"
      >
        <div className="overflow-hidden rounded-3xl border border-line">
          <img
            src={fallbackCover("community-helping-hands-volunteers", 1100, 1000)}
            alt="Các tình nguyện viên cùng nhau sắp xếp hàng cứu trợ"
            className="aspect-[11/10] size-full object-cover"
          />
        </div>
        <div className="absolute -bottom-4 -left-4 hidden rounded-2xl border border-line bg-surface px-5 py-4 shadow-xl shadow-black/10 sm:block">
          <p className="font-mono text-2xl font-semibold tracking-tight text-fg">1:1</p>
          <p className="text-sm text-muted">Trọng số phiếu trên mỗi USDT quyên góp</p>
        </div>
      </motion.div>
    </Container>
  );
}

function LiveCampaigns() {
  const { data, isLoading } = useCampaigns({ status: "FUNDING", page: 1, pageSize: 6 });
  const items = data?.items ?? [];

  if (!isLoading && items.length === 0) return null;

  return (
    <Container className="py-12 sm:py-16">
      <div className="flex items-end justify-between gap-4">
        <h2 className="text-2xl font-semibold tracking-tight text-fg sm:text-3xl">
          Chiến dịch đang gây quỹ
        </h2>
        <Link
          to="/explore"
          className="inline-flex shrink-0 items-center gap-1.5 text-sm font-medium text-accent-text hover:underline"
        >
          Xem tất cả <ArrowRight size={15} weight="bold" />
        </Link>
      </div>

      <div className="mt-8 grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3">
        {isLoading
          ? Array.from({ length: 3 }).map((_, i) => <CampaignCardSkeleton key={i} />)
          : items.map((c) => <CampaignCard key={c.id} c={c} />)}
      </div>
    </Container>
  );
}

function ValueProps() {
  return (
    <Container className="py-12 sm:py-16">
      <div className="grid gap-4 lg:grid-cols-3">
        {/* Big statement */}
        <div className="flex flex-col justify-between rounded-3xl border border-line bg-surface p-8 lg:col-span-2">
          <LockKeyOpen size={28} weight="duotone" className="text-accent" />
          <div className="mt-12">
            <h3 className="text-2xl font-semibold tracking-tight text-fg">
              Tiền không bao giờ qua tay chúng tôi
            </h3>
            <p className="mt-2 max-w-lg leading-relaxed text-muted">
              Mỗi chiến dịch triển khai smart contract riêng. Tiền quyên góp nằm ở đó, không phải
              trong tài khoản công ty, và chỉ có thể di chuyển theo cách smart contract cho phép.
            </p>
          </div>
        </div>

        {/* Donor governed */}
        <div className="rounded-3xl border border-line bg-surface p-8">
          <UsersThree size={28} weight="duotone" className="text-accent" />
          <h3 className="mt-12 text-xl font-semibold tracking-tight text-fg">
            Người ủng hộ quản lý việc chi tiêu
          </h3>
          <p className="mt-2 leading-relaxed text-muted">
            Chủ chiến dịch xin chi tiền theo từng phần. Những người đã quyên góp bỏ phiếu tán thành
            hoặc phản đối từng lần giải ngân.
          </p>
        </div>

        {/* Verified */}
        <div className="rounded-3xl border border-line bg-surface p-8">
          <ShieldCheck size={28} weight="duotone" className="text-accent" />
          <h3 className="mt-12 text-xl font-semibold tracking-tight text-fg">
            Được kiểm duyệt trước khi ra mắt
          </h3>
          <p className="mt-2 leading-relaxed text-muted">
            Mọi chiến dịch đều được người kiểm duyệt kiểm tra và xác minh email trước khi có thể nhận
            dù chỉ một đồng.
          </p>
        </div>

        {/* Transparency — image cell for visual variation */}
        <div className="relative overflow-hidden rounded-3xl border border-line lg:col-span-2">
          <img
            src={fallbackCover("ledger-transparency-open-records", 1000, 600)}
            alt="Một sổ cái mở tượng trưng cho hồ sơ minh bạch"
            className="absolute inset-0 size-full object-cover"
          />
          <div className="absolute inset-0 bg-gradient-to-t from-zinc-950/85 to-zinc-950/20" />
          <div className="relative flex h-full flex-col justify-end p-8">
            <Eye size={26} weight="duotone" className="text-white" />
            <h3 className="mt-4 text-xl font-semibold tracking-tight text-white">
              Đọc toàn bộ câu chuyện on-chain
            </h3>
            <p className="mt-2 max-w-md leading-relaxed text-zinc-200">
              Quyên góp, phiếu bầu và mọi lần giải ngân đều công khai và vĩnh viễn. Bạn có thể tự
              kiểm tra bất kỳ chiến dịch nào.
            </p>
          </div>
        </div>
      </div>
    </Container>
  );
}

function CategoryStrip() {
  const { data } = useCategories();
  const countOf = (code: string) => data?.find((c) => c.code === code)?.count ?? 0;

  return (
    <Container className="py-12 sm:py-16">
      <div className="flex items-end justify-between gap-4">
        <h2 className="text-2xl font-semibold tracking-tight text-fg sm:text-3xl">Tìm theo lĩnh vực</h2>
        <Link
          to="/categories"
          className="inline-flex shrink-0 items-center gap-1.5 text-sm font-medium text-accent-text hover:underline"
        >
          Tất cả danh mục <ArrowRight size={15} weight="bold" />
        </Link>
      </div>
      <div className="mt-8 grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
        {CATEGORIES.map((c) => {
          const Icon = CATEGORY_ICON[c.code];
          return (
            <Link
              key={c.code}
              to={`/explore?category=${c.code}`}
              className="group flex items-center gap-3 rounded-2xl border border-line bg-surface p-4 transition-colors hover:border-line-strong hover:bg-surface-2"
            >
              <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-accent-soft text-accent-soft-fg">
                {Icon && <Icon size={20} weight="duotone" />}
              </span>
              <span className="min-w-0">
                <span className="block truncate text-sm font-medium text-fg">{c.label}</span>
                <span className="font-mono text-xs text-muted tnum">{countOf(c.code)}</span>
              </span>
            </Link>
          );
        })}
      </div>
    </Container>
  );
}

function ClosingCta() {
  return (
    <Container className="py-12 sm:py-20">
      <div className="flex flex-col items-center gap-5 rounded-3xl bg-accent-soft px-6 py-16 text-center">
        <h2 className="max-w-xl text-3xl font-semibold tracking-tight text-accent-soft-fg sm:text-4xl">
          Bạn đang gây quỹ cho điều ý nghĩa?
        </h2>
        <p className="max-w-md leading-relaxed text-accent-soft-fg/80">
          Khởi chạy một chiến dịch minh bạch chỉ trong vài phút. Người ủng hộ gây quỹ, người ủng hộ quản lý.
        </p>
        <ButtonLink to="/creator/new" size="lg">
          Bắt đầu chiến dịch <ArrowRight size={18} weight="bold" />
        </ButtonLink>
      </div>
    </Container>
  );
}
