import { Compass } from "@phosphor-icons/react";
import { Container } from "@/components/layout/Layout";
import { ButtonLink } from "@/components/ui/Button";

export function NotFound() {
  return (
    <Container className="flex min-h-[70dvh] flex-col items-center justify-center py-20 text-center">
      <div className="mb-5 grid size-16 place-items-center rounded-2xl bg-surface-2 text-faint">
        <Compass size={30} weight="regular" />
      </div>
      <p className="font-mono text-sm text-accent-text">404</p>
      <h1 className="mt-1 text-3xl font-semibold tracking-tight text-fg">Không tìm thấy trang</h1>
      <p className="mt-2 max-w-sm text-muted">
        Trang bạn đang tìm đã được chuyển đi hoặc chưa từng tồn tại. Hãy để chúng tôi đưa bạn quay lại với các chiến dịch.
      </p>
      <div className="mt-6 flex gap-3">
        <ButtonLink to="/explore">Khám phá chiến dịch</ButtonLink>
        <ButtonLink to="/" variant="secondary">
          Về trang chủ
        </ButtonLink>
      </div>
    </Container>
  );
}
