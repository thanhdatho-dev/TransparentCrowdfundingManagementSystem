import { lazy, Suspense } from "react";
import { Routes, Route, Outlet } from "react-router-dom";
import { Layout } from "@/components/layout/Layout";
import { RequireAuth } from "@/components/auth/RequireAuth";
import { Loading } from "@/components/ui/States";

// Route-level code splitting keeps the initial bundle lean.
const Home = lazy(() => import("@/pages/Home").then((m) => ({ default: m.Home })));
const Explore = lazy(() => import("@/pages/Explore").then((m) => ({ default: m.Explore })));
const Categories = lazy(() => import("@/pages/Categories").then((m) => ({ default: m.Categories })));
const HowItWorks = lazy(() => import("@/pages/HowItWorks").then((m) => ({ default: m.HowItWorks })));
const Guide = lazy(() => import("@/pages/Guide").then((m) => ({ default: m.Guide })));
const CampaignDetail = lazy(() =>
  import("@/pages/CampaignDetail").then((m) => ({ default: m.CampaignDetail })),
);
const Profile = lazy(() => import("@/pages/Profile").then((m) => ({ default: m.Profile })));
const CreatorDashboard = lazy(() =>
  import("@/pages/creator/CreatorDashboard").then((m) => ({ default: m.CreatorDashboard })),
);
const CreateCampaign = lazy(() =>
  import("@/pages/creator/CreateCampaign").then((m) => ({ default: m.CreateCampaign })),
);
const DraftDetail = lazy(() =>
  import("@/pages/creator/DraftDetail").then((m) => ({ default: m.DraftDetail })),
);
const CreatorAppeals = lazy(() =>
  import("@/pages/creator/CreatorAppeals").then((m) => ({ default: m.CreatorAppeals })),
);
const NotificationsPage = lazy(() =>
  import("@/pages/NotificationsPage").then((m) => ({ default: m.NotificationsPage })),
);
const NotFound = lazy(() => import("@/pages/NotFound").then((m) => ({ default: m.NotFound })));

export function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route
          element={
            <Suspense fallback={<Loading className="min-h-[60dvh]" />}>
              <Outlet />
            </Suspense>
          }
        >
          <Route index element={<Home />} />
          <Route path="explore" element={<Explore />} />
          <Route path="categories" element={<Categories />} />
          <Route path="how-it-works" element={<HowItWorks />} />
          <Route path="guide" element={<Guide />} />
          <Route path="campaigns/:address" element={<CampaignDetail />} />
          <Route path="users/:address" element={<Profile />} />

          <Route
            path="notifications"
            element={
              <RequireAuth>
                <NotificationsPage />
              </RequireAuth>
            }
          />

          <Route
            path="creator"
            element={
              <RequireAuth>
                <CreatorDashboard />
              </RequireAuth>
            }
          />
          <Route
            path="creator/new"
            element={
              <RequireAuth email>
                <CreateCampaign />
              </RequireAuth>
            }
          />
          <Route
            path="creator/draft/:id"
            element={
              <RequireAuth>
                <DraftDetail />
              </RequireAuth>
            }
          />
          <Route
            path="creator/appeals"
            element={
              <RequireAuth>
                <CreatorAppeals />
              </RequireAuth>
            }
          />

          <Route path="*" element={<NotFound />} />
        </Route>
      </Route>
    </Routes>
  );
}
