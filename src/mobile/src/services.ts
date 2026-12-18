/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Ligação dos módulos de núcleo às APIs nativas do Expo (SQLite, SecureStore, Crypto, Location, Network).
import Constants from "expo-constants";
import * as Crypto from "expo-crypto";
import * as Location from "expo-location";
import * as Network from "expo-network";
import * as SecureStore from "expo-secure-store";
import { ApiClient, type TenantInfo, type Tokens } from "./core/api";
import { openDeviceDb } from "./core/expoDb";
import { Onboard } from "./core/onboard";
import { OfflineSession } from "./core/session";
import { LocalStore } from "./core/store";
import { chooseTenant, currentTenant } from "../../shared/core/tenant";
import { setRandomSource, uuidv7 } from "./core/uuid";

setRandomSource((n) => Crypto.getRandomBytes(n));

const kv = {
  get: (k: string) => SecureStore.getItemAsync(k.replace(/[^A-Za-z0-9._-]/g, "_")),
  set: async (k: string, v: string | null) => {
    const key = k.replace(/[^A-Za-z0-9._-]/g, "_");
    if (v === null) await SecureStore.deleteItemAsync(key); else await SecureStore.setItemAsync(key, v);
  },
};

export interface Services {
  store: LocalStore; onboard: Onboard; api: ApiClient; session: OfflineSession; deviceId: string; apiUrl: string;
  /** Empresa do dispositivo (X-Tenant); null até ao primeiro login. */
  tenant: TenantInfo | null;
  setTenant(code: string): Promise<TenantInfo>;
  online(): Promise<boolean>;
  position(): Promise<{ lat: number; lon: number; sogKn: number | null; cogDeg: number | null } | null>;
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
  const svc: Services = {
    store, onboard: new Onboard(store), deviceId, apiUrl,
    api: new ApiClient(apiUrl, deviceId, tokens, fetch, (await currentTenant(store))?.code ?? null),
    tenant: await currentTenant(store),
    async setTenant(code) {
      svc.tenant = await chooseTenant({ store, api: svc.api, session: svc.session, tokens }, code);
      return svc.tenant;
    },
    session: new OfflineSession(kv, (x) => Crypto.digestStringAsync(Crypto.CryptoDigestAlgorithm.SHA256, x)),
    async online() {
      const n = await Network.getNetworkStateAsync().catch(() => null);
      return !!n?.isConnected && n.isInternetReachable !== false;
    },
    async position() {
      const perm = await Location.getForegroundPermissionsAsync();
      if (!perm.granted && !(await Location.requestForegroundPermissionsAsync()).granted) return null;
      const p = await Location.getCurrentPositionAsync({ accuracy: Location.Accuracy.Balanced }).catch(() => null);
      if (!p) return null;
      return { lat: p.coords.latitude, lon: p.coords.longitude, sogKn: p.coords.speed !== null && p.coords.speed >= 0 ? Math.round(p.coords.speed * 1.94384 * 10) / 10 : null, cogDeg: p.coords.heading ?? null };
    },
  };
  return svc;
}
