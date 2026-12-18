/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Empresa do dispositivo (ADR-025): cada tablet/POS trabalha para UMA empresa de cada vez. O código da empresa é
// pedido no primeiro login, validado no servidor (GET /tenant/{código}) e enviado em todos os pedidos (X-Tenant).
// Mudar de empresa apaga os dados locais — e só é permitido sem registos por sincronizar.
import { ApiError, type ApiClient, type TenantInfo, type TokenStore } from "./api";
import type { OfflineSession } from "./session";
import type { LocalStore } from "./store";

export interface TenantDeps { store: LocalStore; api: ApiClient; session: OfflineSession; tokens: TokenStore }

export async function currentTenant(store: LocalStore): Promise<TenantInfo | null> {
  const raw = await store.getMeta("tenant.info");
  return raw ? (JSON.parse(raw) as TenantInfo) : null;
}

export async function chooseTenant(d: TenantDeps, code: string): Promise<TenantInfo> {
  const wanted = code.trim().toLowerCase();
  if (!/^[a-z][a-z0-9-]{1,29}$/.test(wanted)) throw new Error("Código da empresa inválido (ex.: hortomar).");
  let info: TenantInfo;
  try { info = await d.api.tenantInfo(wanted); }
  catch (e) {
    if (e instanceof ApiError && e.status === 404) throw new Error(`Empresa "${wanted}" desconhecida. Confirme o código com o administrador.`);
    throw e;
  }
  if (info.status !== "ACTIVE") throw new Error(`A empresa ${info.name} está suspensa. Contacte o suporte.`);
  const current = await d.store.getMeta("tenant");
  if (current && current !== info.code) {
    const n = await d.store.pendingCount();
    if (n > 0) throw new Error(`Há ${n} registo(s) por sincronizar da empresa atual. Sincronize antes de mudar de empresa.`);
    await d.store.wipe(["apiUrl"]);
    await d.session.clear();
    await d.tokens.save(null);
  }
  await d.store.setMeta("tenant", info.code);
  await d.store.setMeta("tenant.info", JSON.stringify(info));
  d.api.setTenant(info.code);
  return info;
}
