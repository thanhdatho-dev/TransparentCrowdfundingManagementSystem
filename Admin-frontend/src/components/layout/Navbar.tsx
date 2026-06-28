import { NavLink } from "react-router-dom";
import { ShieldCheck } from "@phosphor-icons/react";
import { cn } from "@/lib/cn";
import { useAuth } from "@/auth/AuthProvider";
import { ConnectButton } from "@/components/wallet/ConnectButton";
import { ThemeToggle } from "./ThemeToggle";

const links = [
  { to: "/", label: "Tổng quan", end: true },
  { to: "/queue", label: "Chờ duyệt" },
  { to: "/reports", label: "Báo cáo" },
  { to: "/appeals", label: "Kháng nghị" },
];

export function Navbar() {
  const { isAdmin } = useAuth();

  return (
    <header className="sticky top-0 z-40 border-b border-line bg-bg/80 backdrop-blur">
      <div className="mx-auto flex h-16 max-w-[1200px] items-center gap-6 px-4">
        <NavLink to="/" className="flex items-center gap-2 font-semibold text-fg">
          <ShieldCheck weight="fill" className="size-5 text-accent" />
          Cairn <span className="text-muted">Quản trị</span>
        </NavLink>

        {isAdmin && (
          <nav className="hidden items-center gap-1 md:flex">
            {links.map((l) => (
              <NavLink
                key={l.to}
                to={l.to}
                end={l.end}
                className={({ isActive }) =>
                  cn(
                    "rounded-xl px-3 py-1.5 text-sm font-medium transition",
                    isActive ? "bg-surface-2 text-fg" : "text-muted hover:text-fg hover:bg-surface-2",
                  )
                }
              >
                {l.label}
              </NavLink>
            ))}
          </nav>
        )}

        <div className="ml-auto flex items-center gap-2">
          <ThemeToggle />
          <ConnectButton />
        </div>
      </div>
    </header>
  );
}
