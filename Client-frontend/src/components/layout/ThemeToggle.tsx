import { useEffect, useState } from "react";
import { Moon, Sun } from "@phosphor-icons/react";

type Theme = "light" | "dark";

function current(): Theme {
  return document.documentElement.classList.contains("dark") ? "dark" : "light";
}

export function ThemeToggle() {
  const [theme, setTheme] = useState<Theme>(current);

  useEffect(() => {
    const root = document.documentElement;
    root.classList.toggle("dark", theme === "dark");
    try {
      localStorage.setItem("cairn-theme", theme);
    } catch {
      /* storage blocked */
    }
  }, [theme]);

  return (
    <button
      onClick={() => setTheme((t) => (t === "dark" ? "light" : "dark"))}
      className="grid size-9 place-items-center rounded-xl border border-line text-muted transition-colors hover:bg-surface-2 hover:text-fg"
      aria-label={`Chuyển sang chế độ ${theme === "dark" ? "sáng" : "tối"}`}
      title={`Chuyển sang chế độ ${theme === "dark" ? "sáng" : "tối"}`}
    >
      {theme === "dark" ? <Sun size={18} weight="bold" /> : <Moon size={18} weight="bold" />}
    </button>
  );
}
