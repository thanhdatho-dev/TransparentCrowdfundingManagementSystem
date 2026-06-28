import { Link } from "react-router-dom";
import { Button } from "@/components/ui/Button";

export function NotFound() {
  return (
    <div className="flex min-h-[60dvh] flex-col items-center justify-center text-center">
      <p className="text-5xl font-semibold text-fg">404</p>
      <p className="mt-2 text-muted">Trang này không tồn tại.</p>
      <Link to="/" className="mt-6">
        <Button variant="secondary">Quay lại tổng quan</Button>
      </Link>
    </div>
  );
}
