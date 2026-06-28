import { Link } from "react-router-dom";
import { ArrowUpRight } from "@phosphor-icons/react";
import { CairnMark } from "./Logo";
import { CONTRACTS, EXPLORER_URL, CHAIN_NAME } from "@/lib/constants";

const SCAN = `${EXPLORER_URL}/address`;

const COLS: { heading: string; links: { label: string; to: string; external?: boolean }[] }[] = [
  {
    heading: "Khám phá",
    links: [
      { label: "Khám phá chiến dịch", to: "/explore" },
      { label: "Danh mục", to: "/categories" },
      { label: "Cách hoạt động", to: "/how-it-works" },
      { label: "Hướng dẫn sử dụng", to: "/guide" },
    ],
  },
  {
    heading: "Tạo",
    links: [
      { label: "Tạo chiến dịch", to: "/creator/new" },
      { label: "Chiến dịch của tôi", to: "/creator" },
    ],
  },
  {
    heading: "On-chain",
    links: [
      { label: "Funding factory", to: `${SCAN}/${CONTRACTS.platform}`, external: true },
      { label: "USDT (thử nghiệm)", to: `${SCAN}/${CONTRACTS.mockUsdt}`, external: true },
    ],
  },
];

export function Footer() {
  return (
    <footer className="border-t border-line bg-surface">
      <div className="mx-auto max-w-7xl px-4 py-14 sm:px-6 lg:px-8">
        <div className="grid grid-cols-2 gap-10 md:grid-cols-4">
          <div className="col-span-2 md:col-span-1">
            <Link to="/" className="inline-flex items-center gap-2 font-semibold tracking-tight">
              <CairnMark />
              <span className="text-lg text-fg">Cairn</span>
            </Link>
            <p className="mt-3 max-w-xs text-sm leading-relaxed text-muted">
              Gây quỹ cộng đồng phi tập trung trên Ethereum. Tiền chỉ được chuyển khi bạn ký, và mọi
              khoản quyên góp cũng như chi tiêu đều có thể kiểm chứng on-chain.
            </p>
          </div>

          {COLS.map((col) => (
            <div key={col.heading}>
              <h3 className="text-sm font-semibold text-fg">{col.heading}</h3>
              <ul className="mt-3 space-y-2.5">
                {col.links.map((l) =>
                  l.external ? (
                    <li key={l.label}>
                      <a
                        href={l.to}
                        target="_blank"
                        rel="noreferrer"
                        className="inline-flex items-center gap-1 text-sm text-muted transition-colors hover:text-fg"
                      >
                        {l.label}
                        <ArrowUpRight size={13} weight="bold" className="text-faint" />
                      </a>
                    </li>
                  ) : (
                    <li key={l.label}>
                      <Link
                        to={l.to}
                        className="text-sm text-muted transition-colors hover:text-fg"
                      >
                        {l.label}
                      </Link>
                    </li>
                  ),
                )}
              </ul>
            </div>
          ))}
        </div>

        <div className="mt-12 flex flex-col items-start justify-between gap-3 border-t border-line pt-6 text-xs text-muted sm:flex-row sm:items-center">
          <p>Cairn chạy trên testnet {CHAIN_NAME}. Quyên góp dùng USDT thử nghiệm và không có giá trị thực tế.</p>
          <p>Được xây dựng cho hoạt động thiện nguyện minh bạch.</p>
        </div>
      </div>
    </footer>
  );
}
