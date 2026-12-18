/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { createContext, useContext, type ReactNode } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "./client";
import type { TenantPublic } from "./tenant";

export interface Me {
  id: string;
  username: string;
  displayName: string;
  email: string;
  employeeId: number | null;
  locale: string;
  twoFactorEnabled: boolean;
  roles: string[];
  vesselScopes: { role: string; vesselId: number }[] | string[];
  tenant: TenantPublic | null;
}

export const ROLE_LABEL: Record<string, string> = {
  ADMIN: "Administrador",
  MANAGEMENT: "Direção",
  FLEET_MANAGER: "Gestor de frota",
  MASTER: "Mestre",
  SALES_OPERATOR: "Vendas",
  FINANCE: "Financeiro",
  ACCOUNTANT: "Contabilista",
  PARTNER: "Sócio",
};

interface Session {
  me: Me | null;
  loading: boolean;
  refresh: () => Promise<unknown>;
  logout: () => Promise<void>;
  hasRole: (...roles: string[]) => boolean;
}

const Ctx = createContext<Session | null>(null);

export function SessionProvider({ children }: { children: ReactNode }) {
  const qc = useQueryClient();
  const q = useQuery({
    queryKey: ["me"],
    queryFn: () =>
      api.get<Me>("/auth/me").catch((e) => {
        if (e.status === 401) return null;
        throw e;
      }),
    staleTime: 5 * 60_000,
    retry: false,
  });
  const me = q.data ?? null;
  const value: Session = {
    me,
    loading: q.isPending,
    refresh: () => q.refetch(),
    logout: async () => {
      await api.post("/auth/logout").catch(() => undefined);
      // primeiro a sessão (o observador de ["me"] continua ligado à mesma entrada da cache), depois o resto dos dados do utilizador anterior
      qc.setQueryData(["me"], null);
      qc.removeQueries({ predicate: (x) => x.queryKey[0] !== "me" });
    },
    hasRole: (...roles) => !!me && roles.some((r) => me.roles.includes(r)),
  };
  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export function useSession() {
  const s = useContext(Ctx);
  if (!s) throw new Error("SessionProvider em falta");
  return s;
}

/** Papéis com escrita no FPS (embarcações, eventos, planeamento) — espelha a política fps.write da API. */
export const FPS_WRITE = ["MANAGEMENT", "FLEET_MANAGER"];
