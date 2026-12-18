/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Ligação do núcleo do POS às APIs nativas (SQLite, SecureStore, Crypto, Network) e à impressora interna.
import Constants from "expo-constants";
import * as Crypto from "expo-crypto";
import * as Network from "expo-network";
import * as SecureStore from "expo-secure-store";
import { NativeModules } from "react-native";
import { ApiClient, type TenantInfo, type Tokens } from "../../shared/core/api";
import { OfflineSession } from "../../shared/core/session";
import { LocalStore } from "../../shared/core/store";
import { chooseTenant, currentTenant } from "../../shared/core/tenant";
import { setRandomSource, uuidv7 } from "../../shared/core/uuid";
import { openDeviceDb } from "./core/expoDb";
import { PosEngine } from "./core/pos";
import { SunmiPrinter, type Printer, type SunmiNative } from "./core/printer";

setRandomSource((n) => Crypto.getRandomBytes(n));

const kv = {
  get: (k: string) => SecureStore.getItemAsync(k.replace(/[^A-Za-z0-9._-]/g, "_")),
  set: async (k: string, v: string | null) => {
    const key = k.replace(/[^A-Za-z0-9._-]/g, "_");
    if (v === null) await SecureStore.deleteItemAsync(key); else await SecureStore.setItemAsync(key, v);
  },
};

export interface Services {
  pos: PosEngine; store: LocalStore; api: ApiClient; session: OfflineSession; printer: Printer; deviceId: string; apiUrl: string;
  /** Empresa do dispositivo (X-Tenant); null até ao primeiro login. */
  tenant: TenantInfo | null;
  setTenant(code: string): Promise<TenantInfo>;
  user: { id: string; name: string } | null;
  setUser(u: { id: string; name: string } | null): Promise<void>;
  online(): Promise<boolean>;
}

export async function createServices(): Promise<Services> {
  const db = await openDeviceDb();
  const store = new LocalStore(db);
  let deviceId = await kv.get("device.id");
  if (!deviceId) { deviceId = uuidv7(); await kv.set("device.id", deviceId); }
  // Servidor por configuração (não se pede no login): EXPO_PUBLIC_API_URL no build, senão expo.extra.apiUrl do app.json
  const apiUrl = (process.env.EXPO_PUBLIC_API_URL || (Constants.expoConfig?.extra?.apiUrl as string | undefined) || "https://hortogest.hortomar.ao").replace(/\/+$/, "");
  const tokens = {
    load: async () => { const t = await kv.get("auth.tokens"); return t ? (JSON.parse(t) as Tokens) : null; },
    save: (t: Tokens | null) => kv.set("auth.tokens", t ? JSON.stringify(t) : null),
  };
  const pos = new PosEngine(db, store, deviceId);
  await pos.init();
  // Módulo nativo da impressora interna Sunmi (nome do binding a confirmar na compilação do APK)
  const native = (NativeModules.SunmiPrinterModule ?? NativeModules.SunmiInnerPrinter ?? null) as SunmiNative | null;
  const saved = await kv.get("pos.user");
  const svc: Services = {
    pos, store, deviceId, apiUrl, printer: new SunmiPrinter(native),
    api: new ApiClient(apiUrl, deviceId, tokens, fetch, (await currentTenant(store))?.code ?? null),
    tenant: await currentTenant(store),
    async setTenant(code) {
      svc.tenant = await chooseTenant({ store, api: svc.api, session: svc.session, tokens }, code);
      return svc.tenant;
    },
    session: new OfflineSession(kv, (x) => Crypto.digestStringAsync(Crypto.CryptoDigestAlgorithm.SHA256, x)),
    user: saved ? JSON.parse(saved) : null,
    async setUser(u) { svc.user = u; await kv.set("pos.user", u ? JSON.stringify(u) : null); },
    async online() {
      const n = await Network.getNetworkStateAsync().catch(() => null);
      return !!n?.isConnected && n.isInternetReachable !== false;
    },
  };
  return svc;
}
