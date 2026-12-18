/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  RouterProvider,
} from "@tanstack/react-router";
import { ApiError, setUnauthorizedHandler } from "./api/client";
import { SessionProvider, useSession } from "./api/session";
import { Shell } from "./components/Shell";
import { Loading, ToastProvider } from "./components/ui";
import { Admin } from "./pages/plt/Admin";
import { Fleet } from "./pages/fps/Fleet";
import { FishingDetail } from "./pages/fps/FishingDetail";
import { FishingList } from "./pages/fps/FishingList";
import { Home } from "./pages/emd/Home";
import { Login, TwoFactorSetup } from "./pages/plt/Login";
import { PlanFishing } from "./pages/fps/PlanFishing";
import { Staff } from "./pages/fps/Staff";
import { Vessel } from "./pages/fps/Vessel";
import { BuyerDetail, Buyers } from "./pages/fss/Buyers";
import { Cash } from "./pages/fss/Cash";
import { Catalog } from "./pages/fss/Catalog";
import { Fiscal } from "./pages/fss/Fiscal";
import { LandingDetailPage, Landings } from "./pages/fss/Landings";
import { Sales } from "./pages/fss/Sales";
import { SalesDocument } from "./pages/fss/SalesDocument";
import { SalesReports } from "./pages/fss/SalesReports";
import { ExpenseDetail, Expenses } from "./pages/ems/Expenses";
import { Suppliers } from "./pages/ems/Suppliers";
import { Payroll } from "./pages/ems/Payroll";
import { Results } from "./pages/ems/Results";
import { CostReports } from "./pages/ems/CostReports";
import { EmsConfig } from "./pages/ems/EmsConfig";
import { MobileExpense } from "./pages/ems/MobileExpense";
import "./styles/mare.css";

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      refetchOnWindowFocus: true,
      retry: (n, e) => !(e instanceof ApiError && e.status < 500) && n < 2,
    },
  },
});
setUnauthorizedHandler(() => queryClient.setQueryData(["me"], null));

// ------------------------------------------------------------------ rotas (TanStack Router, definidas em código)
const rootRoute = createRootRoute({ component: () => <Outlet /> });
const shell = createRoute({
  getParentRoute: () => rootRoute,
  id: "shell",
  component: Shell,
});
const routeTree = rootRoute.addChildren([
  shell.addChildren([
    createRoute({ getParentRoute: () => shell, path: "/", component: Home }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fleet",
      component: Fleet,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fleet/$id",
      component: Vessel,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fishing",
      component: FishingList,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fishing/new",
      component: PlanFishing,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fishing/$uid",
      component: FishingDetail,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fishing/$uid/edit",
      component: PlanFishing,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/staff",
      component: Staff,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/admin",
      component: Admin,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/sales",
      component: Sales,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/sales/$uid",
      component: SalesDocument,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/buyers",
      component: Buyers,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/buyers/$uid",
      component: BuyerDetail,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/landings",
      component: Landings,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/landings/$uid",
      component: LandingDetailPage,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/cash",
      component: Cash,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/products",
      component: Catalog,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/sales-reports",
      component: SalesReports,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/fiscal",
      component: Fiscal,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/expenses",
      component: Expenses,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/expenses/$uid",
      component: ExpenseDetail,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/suppliers",
      component: Suppliers,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/payroll",
      component: Payroll,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/results",
      component: Results,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/cost-reports",
      component: CostReports,
    }),
    createRoute({
      getParentRoute: () => shell,
      path: "/ems-config",
      component: EmsConfig,
    }),
  ]),
  // registo rápido no telemóvel (PWA), fora do layout com menu lateral
  createRoute({
    getParentRoute: () => rootRoute,
    path: "/m/despesa",
    component: MobileExpense,
  }),
]);
const router = createRouter({
  routeTree,
  defaultPreload: "intent",
  defaultNotFoundComponent: () => (
    <div className="empty">Página não encontrada.</div>
  ),
});
declare module "@tanstack/react-router" {
  interface Register {
    router: typeof router;
  }
}

/** Porta de entrada: sem sessão → login; sessão sem 2FA → ativação obrigatória (PLTR-001); caso contrário a aplicação. */
function Gate() {
  const { me, loading } = useSession();
  if (loading) return <Loading label="A iniciar…" />;
  if (!me) return <Login />;
  if (!me.twoFactorEnabled) return <TwoFactorSetup />;
  return <RouterProvider router={router} />;
}

// service worker só no build de produção (em desenvolvimento o Vite serve os módulos diretamente)
if ("serviceWorker" in navigator && import.meta.env.PROD)
  window.addEventListener("load", () => {
    void navigator.serviceWorker.register("/sw.js").catch(() => undefined);
  });

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <SessionProvider>
        <ToastProvider>
          <Gate />
        </ToastProvider>
      </SessionProvider>
    </QueryClientProvider>
  </StrictMode>,
);
