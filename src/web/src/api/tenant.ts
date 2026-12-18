/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Multi-empresa (ADR-020): a empresa é dada pelo subdomínio (hortomar.hortogest.ao) ou escolhida no ecrã de entrada.
// O código escolhido fica neste navegador e vai em cada pedido no cabeçalho X-Tenant; a sessão (cookie) fica presa a
// essa empresa no servidor, por isso os pedidos do próprio navegador (imagens, downloads) continuam na empresa certa.
import { useQuery } from "@tanstack/react-query";

export interface TenantPublic {
  code: string;
  name: string;
  primaryColor: string | null;
  logoUrl: string;
  hasLogo: boolean;
  status: string;
}

const KEY = "hortogest.tenant";

export function storedTenant(): string | null {
  try {
    return localStorage.getItem(KEY);
  } catch {
    return null;
  }
}

export function storeTenant(code: string | null) {
  try {
    if (code) localStorage.setItem(KEY, code);
    else localStorage.removeItem(KEY);
  } catch {
    /* navegação privada */
  }
}

/** Cabeçalhos a juntar a cada pedido à API. */
export function tenantHeaders(): Record<string, string> {
  const t = storedTenant();
  return t ? { "X-Tenant": t } : {};
}

export interface CurrentTenant {
  tenant: TenantPublic | null;
  source: string | null;
  directory: boolean;
}

async function getJson<T>(url: string): Promise<T> {
  const res = await fetch(url, {
    headers: { Accept: "application/json", ...tenantHeaders() },
    credentials: "same-origin",
  });
  if (res.status === 404)
    throw Object.assign(
      new Error("Empresa desconhecida. Verifique o código da empresa."),
      { status: 404 }
    );
  if (!res.ok) throw new Error(`Erro ${res.status}`);
  return res.json() as Promise<T>;
}

/** Empresa determinada pelo endereço/cabeçalho (null → o utilizador tem de escolher). */
export function useCurrentTenant() {
  return useQuery({
    queryKey: ["tenant", "current", storedTenant()],
    queryFn: async () => {
      try {
        return await getJson<CurrentTenant>("/tenant/current");
      } catch (e) {
        if ((e as { status?: number }).status === 404) {
          storeTenant(null);
          return await getJson<CurrentTenant>("/tenant/current");
        } // código guardado já não existe
        throw e;
      }
    },
    staleTime: 5 * 60_000,
  });
}

export function useTenantDirectory(enabled: boolean) {
  return useQuery({
    queryKey: ["tenant", "directory"],
    enabled,
    queryFn: () => getJson<TenantPublic[]>("/tenant/directory"),
    staleTime: 5 * 60_000,
  });
}

export const lookupTenant = (code: string) =>
  getJson<TenantPublic>(
    `/tenant/${encodeURIComponent(code.trim().toLowerCase())}`
  );

/** Aplica a cor da empresa como acento da interface. */
export function applyBrand(t: TenantPublic | null | undefined) {
  const root = document.documentElement;
  if (t?.primaryColor) root.style.setProperty("--tenant", t.primaryColor);
  else root.style.removeProperty("--tenant");
  document.title = t ? `HortoGest · ${t.name}` : "HortoGest";
}
