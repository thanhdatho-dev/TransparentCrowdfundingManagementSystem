import { useState } from "react";
import { Link, NavLink } from "react-router-dom";
import { List, X, Plus } from "@phosphor-icons/react";
import { Logo } from "./Logo";
import { ThemeToggle } from "./ThemeToggle";
import { ConnectButton } from "@/components/wallet/ConnectButton";
import { NotificationBell } from "@/components/notifications/NotificationBell";
import { useAuth } from "@/auth/AuthProvider";
import { cn } from "@/lib/cn";

const LINKS = [
  { to: "/explore", label: "Khám phá" },
  { to: "/categories", label: "Danh mục" },
  { to: "/how-it-works", label: "Cách hoạt động" },
  { to: "/guide", label: "Hướng dẫn" },
];

export function Navbar() {
  const [open, setOpen] = useState(false);
  const { status } = useAuth();

  return (
    <header className="sticky top-0 z-40 border-b border-line bg-bg/80 backdrop-blur-md">
      <div className="mx-auto flex h-16 max-w-7xl items-center gap-4 px-4 sm:px-6 lg:px-8">
        <Logo />

        <nav className="ml-4 hidden items-center gap-1 lg:flex">
          {LINKS.map((l) => (
            <NavLink
              key={l.to}
              to={l.to}
              className={({ isActive }) =>
                cn(
                  "rounded-lg px-3 py-2 text-sm font-medium transition-colors",
                  isActive ? "text-fg" : "text-muted hover:text-fg",
                )
              }
            >
              {l.label}
            </NavLink>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-2">
          <Link
            to="/creator/new"
            className="hidden items-center gap-1.5 rounded-xl px-3 py-2 text-sm font-medium text-muted transition-colors hover:text-fg sm:inline-flex"
          >
            <Plus size={16} weight="bold" /> Tạo chiến dịch
          </Link>
          <div className="hidden sm:block">
            <ThemeToggle />
          </div>
          {status === "authenticated" && <NotificationBell />}
          <ConnectButton />
          <button
            className="grid size-9 place-items-center rounded-xl border border-line text-muted lg:hidden"
            onClick={() => setOpen((o) => !o)}
            aria-label="Menu"
            aria-expanded={open}
          >
            {open ? <X size={18} weight="bold" /> : <List size={18} weight="bold" />}
          </button>
        </div>
      </div>

      {open && (
        <div className="border-t border-line bg-surface lg:hidden">
          <nav className="mx-auto flex max-w-7xl flex-col gap-1 px-4 py-3 sm:px-6">
            {LINKS.map((l) => (
              <NavLink
                key={l.to}
                to={l.to}
                onClick={() => setOpen(false)}
                className={({ isActive }) =>
                  cn(
                    "rounded-xl px-3 py-2.5 text-sm font-medium",
                    isActive ? "bg-surface-2 text-fg" : "text-muted",
                  )
                }
              >
                {l.label}
              </NavLink>
            ))}
            <Link
              to="/creator/new"
              onClick={() => setOpen(false)}
              className="mt-1 inline-flex items-center gap-1.5 rounded-xl bg-surface-2 px-3 py-2.5 text-sm font-medium text-fg"
            >
              <Plus size={16} weight="bold" /> Tạo chiến dịch
            </Link>
            <div className="mt-2 flex items-center justify-between border-t border-line pt-3">
              <span className="text-sm text-muted">Giao diện</span>
              <ThemeToggle />
            </div>
          </nav>
        </div>
      )}
    </header>
  );
}
