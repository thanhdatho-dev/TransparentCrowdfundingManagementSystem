import { Link } from "react-router-dom";
import { ClipboardText, Flag, Scales, ArrowRight } from "@phosphor-icons/react";
import { Card, CardBody } from "@/components/ui/Card";
import { Skeleton } from "@/components/ui/States";
import { useAppeals, usePending, useReports } from "@/hooks/queries";
import { useAuth } from "@/auth/AuthProvider";
import { shortAddress } from "@/lib/format";

export function Dashboard() {
  const pending = usePending(undefined, 1); // undefined → backend defaults to PENDING (awaiting review)
  const reports = useReports(undefined, 1);
  const appeals = useAppeals(undefined, 1);
  const { address } = useAuth();

  const cards = [
    {
      to: "/queue",
      label: "Chờ duyệt",
      hint: "Chiến dịch đã gửi để phê duyệt",
      icon: <ClipboardText weight="duotone" className="size-6 text-accent" />,
      total: pending.data?.total,
      loading: pending.isLoading,
    },
    {
      to: "/reports",
      label: "Báo cáo",
      hint: "Khiếu nại của người ủng hộ trên các chiến dịch",
      icon: <Flag weight="duotone" className="size-6 text-warn" />,
      total: reports.data?.total,
      loading: reports.isLoading,
    },
    {
      to: "/appeals",
      label: "Kháng nghị",
      hint: "Phản hồi của chủ chiến dịch đối với báo cáo",
      icon: <Scales weight="duotone" className="size-6 text-info" />,
      total: appeals.data?.total,
      loading: appeals.isLoading,
    },
  ];

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-2xl font-semibold text-fg">Tổng quan kiểm duyệt</h1>
        <p className="mt-1 text-sm text-muted">
          Đang đăng nhập với tư cách chủ sở hữu nền tảng{" "}
          <span className="font-mono text-fg">{shortAddress(address)}</span>.
        </p>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        {cards.map((c) => (
          <Link key={c.to} to={c.to} className="group">
            <Card className="transition group-hover:border-line-strong">
              <CardBody className="flex flex-col gap-4">
                <div className="flex items-start justify-between">
                  {c.icon}
                  <ArrowRight className="size-4 text-faint transition group-hover:translate-x-0.5 group-hover:text-fg" />
                </div>
                <div>
                  {c.loading ? (
                    <Skeleton className="h-8 w-12" />
                  ) : (
                    <p className="text-3xl font-semibold text-fg tnum">{c.total ?? 0}</p>
                  )}
                  <p className="mt-1 font-medium text-fg">{c.label}</p>
                  <p className="text-sm text-muted">{c.hint}</p>
                </div>
              </CardBody>
            </Card>
          </Link>
        ))}
      </div>
    </div>
  );
}
