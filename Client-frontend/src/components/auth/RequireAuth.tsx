import { useEffect, useState, type ReactNode } from "react";
import { LockKeyIcon, EnvelopeSimpleIcon, SealCheckIcon } from "@phosphor-icons/react";
import { useAuth } from "@/auth/AuthProvider";
import { ConnectButton } from "@/components/wallet/ConnectButton";
import { Button } from "@/components/ui/Button";
import { Loading } from "@/components/ui/States";
import { Container } from "@/components/layout/Layout";
import { EmailVerifyDialog } from "./EmailVerifyDialog";

/**
 * Gate a route behind a verified wallet session, and optionally a verified email.
 * The server is still the real guard; this is the UX funnel.
 */
export function RequireAuth({ children, email = false }: { children: ReactNode; email?: boolean }) {
  const { status, emailVerified, refreshMe } = useAuth();
  const [verifyOpen, setVerifyOpen] = useState(false);

  // If an email is required but the client thinks it's unverified, re-check the
  // server once — the user may have verified in another session/tab.
  useEffect(() => {
    if (email && status === "authenticated" && !emailVerified) {
      void refreshMe();
    }
  }, [email, status, emailVerified, refreshMe]);

  if (status === "loading") {
    return <Loading label="Đang khôi phục phiên của bạn" />;
  }

  // Step 1 — wallet session.
  if (status !== "authenticated") {
    return (
      <Gate
        icon={<LockKeyIcon size={26} weight="bold" />}
        title="Đăng nhập để tiếp tục"
        body="Kết nối ví và ký một thông điệp miễn phí để quản lý chiến dịch. Không mật khẩu, không gas."
      >
        <ConnectButton />
      </Gate>
    );
  }

  // Step 2 — verified email (creators only).
  if (email && !emailVerified) {
    return (
      <Gate
        icon={<EnvelopeSimpleIcon size={26} weight="bold" />}
        title="Xác minh email để tạo chiến dịch"
        body="Ngoài việc đăng nhập, chủ chiến dịch xác nhận một email để chúng tôi có thể liên hệ với bạn về chiến dịch và quá trình kiểm duyệt. Người ủng hộ không bao giờ thấy email này."
      >
        <Button onClick={() => setVerifyOpen(true)}>
          <SealCheckIcon size={18} weight="bold" /> Xác minh email
        </Button>
        <EmailVerifyDialog
          open={verifyOpen}
          onClose={() => setVerifyOpen(false)}
          onVerified={() => refreshMe()}
        />
      </Gate>
    );
  }

  return <>{children}</>;
}

function Gate({
  icon,
  title,
  body,
  children,
}: {
  icon: ReactNode;
  title: string;
  body: string;
  children: ReactNode;
}) {
  return (
    <Container className="flex min-h-[60dvh] flex-col items-center justify-center py-16 text-center">
      <div className="mb-5 grid size-14 place-items-center rounded-2xl bg-accent-soft text-accent-soft-fg">
        {icon}
      </div>
      <h1 className="text-2xl font-semibold tracking-tight text-fg">{title}</h1>
      <p className="mt-2 max-w-sm text-muted">{body}</p>
      <div className="mt-6">{children}</div>
    </Container>
  );
}
