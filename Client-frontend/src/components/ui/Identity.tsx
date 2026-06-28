import { useState } from "react";
import { Check, Copy } from "@phosphor-icons/react";
import { shortAddress } from "@/lib/format";
import { cn } from "@/lib/cn";

// Deterministic gradient from an address — gives every wallet a stable, specific
// identity mark (no generic "egg" avatars, per Section 9.D).
function hueFromAddress(addr: string): [number, number] {
  let h = 0;
  for (let i = 2; i < addr.length; i++) h = (h * 31 + addr.charCodeAt(i)) % 360;
  return [h, (h + 64) % 360];
}

export function Avatar({
  address,
  src,
  size = 40,
  className,
}: {
  address?: string | null;
  src?: string | null;
  size?: number;
  className?: string;
}) {
  const addr = address ?? "0x0000000000000000000000000000000000000000";
  const [h1, h2] = hueFromAddress(addr);
  if (src) {
    return (
      <img
        src={src}
        alt=""
        width={size}
        height={size}
        className={cn("rounded-full object-cover", className)}
        style={{ width: size, height: size }}
      />
    );
  }
  return (
    <span
      aria-hidden
      className={cn("inline-block shrink-0 rounded-full ring-1 ring-line", className)}
      style={{
        width: size,
        height: size,
        background: `linear-gradient(135deg, hsl(${h1} 65% 55%), hsl(${h2} 70% 45%))`,
      }}
    />
  );
}

export function CopyButton({ value, label }: { value: string; label?: string }) {
  const [copied, setCopied] = useState(false);
  return (
    <button
      type="button"
      onClick={async () => {
        try {
          await navigator.clipboard.writeText(value);
          setCopied(true);
          setTimeout(() => setCopied(false), 1500);
        } catch {
          /* clipboard blocked */
        }
      }}
      className="inline-flex items-center gap-1.5 text-muted transition-colors hover:text-fg"
      aria-label={label ?? "Copy"}
    >
      {copied ? <Check size={14} weight="bold" className="text-accent" /> : <Copy size={14} />}
    </button>
  );
}

/** Monospace address chip with avatar + copy. */
export function AddressChip({
  address,
  src,
  className,
}: {
  address: string;
  src?: string | null;
  className?: string;
}) {
  return (
    <span className={cn("inline-flex items-center gap-2", className)}>
      <Avatar address={address} src={src} size={22} />
      <span className="font-mono text-sm text-fg">{shortAddress(address)}</span>
      <CopyButton value={address} label="Copy address" />
    </span>
  );
}
