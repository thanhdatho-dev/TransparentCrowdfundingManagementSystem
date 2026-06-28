import { lazy, Suspense } from "react";
import { Routes, Route, Outlet } from "react-router-dom";
import { Layout } from "@/components/layout/Layout";
import { RequireAdmin } from "@/components/RequireAdmin";
import { Loading } from "@/components/ui/States";

const Dashboard = lazy(() => import("@/pages/Dashboard").then((m) => ({ default: m.Dashboard })));
const PendingQueue = lazy(() =>
  import("@/pages/PendingQueue").then((m) => ({ default: m.PendingQueue })),
);
const CampaignReview = lazy(() =>
  import("@/pages/CampaignReview").then((m) => ({ default: m.CampaignReview })),
);
const Reports = lazy(() => import("@/pages/Reports").then((m) => ({ default: m.Reports })));
const ReportedCampaignDetail = lazy(() =>
  import("@/pages/ReportedCampaignDetail").then((m) => ({ default: m.ReportedCampaignDetail })),
);
const ReportDetail = lazy(() =>
  import("@/pages/ReportDetail").then((m) => ({ default: m.ReportDetail })),
);
const Appeals = lazy(() => import("@/pages/Appeals").then((m) => ({ default: m.Appeals })));
const AppealDetail = lazy(() =>
  import("@/pages/AppealDetail").then((m) => ({ default: m.AppealDetail })),
);
const NotFound = lazy(() => import("@/pages/NotFound").then((m) => ({ default: m.NotFound })));

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route
          element={
            <Suspense fallback={<Loading className="min-h-[60dvh]" />}>
              <RequireAdmin>
                <Outlet />
              </RequireAdmin>
            </Suspense>
          }
        >
          <Route index element={<Dashboard />} />
          <Route path="queue" element={<PendingQueue />} />
          <Route path="queue/:id" element={<CampaignReview />} />
          <Route path="reports" element={<Reports />} />
          <Route path="reports/campaign/:campaignId" element={<ReportedCampaignDetail />} />
          <Route path="reports/:id" element={<ReportDetail />} />
          <Route path="appeals" element={<Appeals />} />
          <Route path="appeals/:id" element={<AppealDetail />} />
          <Route path="*" element={<NotFound />} />
        </Route>
      </Route>
    </Routes>
  );
}
