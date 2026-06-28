import type { ReactNode } from "react";
import { Lock, ShieldWarning } from "@phosphor-icons/react";
import { useAuth } from "@/auth/AuthProvider";
import { Loading } from "@/components/ui/States";
import { ConnectButton } from "@/components/wallet/ConnectButton";
import { shortAddress } from "@/lib/format";

/**
 * Gate every admin surface. The server is the real guard (every /admin/* call is
 * role-checked); this only shapes the UI. Admin = the platform deployer/owner wallet,
 * which the backend auto-grants the Admin role on SIWE sign-in.
 */
export function RequireAdmin({ children }: { children: ReactNode }) {
  const { status, isConnected, isAdmin, address } = useAuth();

  if (status === "loading") return <Loading className="min-h-[60dvh]" label="Đang khôi phục phiên…" />;

  if (status !== "authenticated") {
    return (
      <Gate
        icon={<Lock className="size-8" />}
        title={isConnected ? "Đăng nhập để tiếp tục" : "Kết nối ví nền tảng"}
        hint="Quyền truy cập quản trị chỉ dành cho ví đã triển khai CrowdFundingPlatform. Hãy kết nối ví đó và ký tin nhắn để tiếp tục."
      />
    );
  }

  if (!isAdmin) {
    return (
      <Gate
        icon={<ShieldWarning className="size-8 text-warn" />}
        title="Không phải ví quản trị"
        hint={`${shortAddress(address)} đã đăng nhập nhưng không phải chủ sở hữu nền tảng. Hãy chuyển sang ví đã triển khai để truy cập bảng điều khiển.`}
      />
    );
  }

  return <>{children}</>;
}

function Gate({ icon, title, hint }: { icon: ReactNode; title: string; hint: string }) {
  return (
    <div className="mx-auto flex min-h-[60dvh] max-w-md flex-col items-center justify-center text-center">
      <div className="mb-4 text-faint">{icon}</div>
      <h1 className="text-xl font-semibold text-fg">{title}</h1>
      <p className="mt-2 text-sm text-muted">{hint}</p>
      <div className="mt-6">
        <ConnectButton />
      </div>
    </div>
  );
}
