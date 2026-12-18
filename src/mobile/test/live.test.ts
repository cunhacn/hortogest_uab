/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Teste de contrato contra a API real (só corre com HORTOGEST_URL, ex.: tools/mobile-contract.sh).
// Usa o tablet de demonstração (aprovado e atribuído à Hortomar I) e o utilizador "mestre".
import { createHmac } from "node:crypto";
import { describe, expect, it } from "vitest";
import { ApiClient, type Tokens, type TokenStore } from "../src/core/api";
import { Onboard } from "../src/core/onboard";
import { LocalStore } from "../src/core/store";
import { memDb } from "./memdb";

const URL_ = process.env.HORTOGEST_URL;
const PASSWORD = process.env.HORTOGEST_DEMO_PASSWORD ?? "";   // definida pelo script de contrato (ou no .env)
const TENANT = process.env.HORTOGEST_TENANT ?? "hortomar";   // empresa (X-Tenant, ADR-020)
const DEVICE = "01926000-0000-7000-8000-00000000d001";
const FIS = "01926000-0000-7000-8000-0000000f0101";

function totp(base32: string, at = Date.now()) {
  const a = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
  const bits = base32.toUpperCase().split("").map((c) => a.indexOf(c).toString(2).padStart(5, "0")).join("");
  const key = Buffer.from(bits.match(/.{8}/g)!.map((b) => parseInt(b, 2)));
  const ctr = Buffer.alloc(8); ctr.writeBigUInt64BE(BigInt(Math.floor(at / 30_000)));
  const h = createHmac("sha1", key).update(ctr).digest(); const o = h[h.length - 1] & 15;
  return String((h.readUInt32BE(o) & 0x7fffffff) % 1_000_000).padStart(6, "0");
}

class MemTokens implements TokenStore {
  t: Tokens | null = null;
  async load() { return this.t; }
  async save(t: Tokens | null) { this.t = t; }
}

describe.skipIf(!URL_ || !PASSWORD)("contrato com a API real", () => {
  it("o tablet inicia e finaliza uma pesca offline e sincroniza sem recusas", { timeout: 60_000 }, async () => {
    const post = (path: string, body: unknown, token?: string) => fetch(URL_ + path, { method: "POST", headers: { "Content-Type": "application/json", "X-Tenant": TENANT, ...(token ? { Authorization: `Bearer ${token}` } : {}) }, body: JSON.stringify(body) });
    // primeiro acesso: ativar 2FA (PLTR-001)
    const first = await post("/auth/login", { username: "mestre", password: PASSWORD });
    let key = process.env.MESTRE_TOTP_KEY ?? "";
    if (first.ok) {
      const tok = ((await first.json()) as { accessToken: string }).accessToken;
      key = ((await (await fetch(URL_ + "/auth/2fa", { headers: { Authorization: `Bearer ${tok}`, "X-Tenant": TENANT } })).json()) as { sharedKey: string }).sharedKey;
      expect((await post("/auth/2fa/enable", { code: totp(key) }, tok)).ok).toBe(true);
    }
    const tokens = new MemTokens();
    const api = new ApiClient(URL_!, DEVICE, tokens, fetch, TENANT);
    expect((await api.tenantInfo(TENANT)).status).toBe("ACTIVE");
    await api.login("mestre", PASSWORD, totp(key, Date.now() + 30_000));
    expect((await api.me()).roles).toContain("MASTER");
    expect((await api.deviceStatus()).status).toBe("ACTIVE");

    const store = new LocalStore(await memDb());
    await store.refreshReference(api);
    const r0 = await store.sync(api);
    expect(r0.error).toBeUndefined();
    const onboard = new Onboard(store);
    const ref = await onboard.ref();
    expect(ref.vessel.name).toBe("Hortomar I");
    const f = (await store.get("FISHING", FIS))!;
    expect(f.fis_status).toBe("PLANNED");

    const crew = await onboard.crew(FIS);
    const presences = Object.fromEntries(crew.map((c) => [Number(c.fsc_emp_id), true]));
    const start = new Date(Date.now() - 4 * 3600_000);
    await onboard.startFishing(FIS, { presences, fuelLitres: 4900, engineHours: 12650, authorization: f.fis_risk_level === "RED" ? "Autorizado pelo gestor (teste)" : undefined, at: start });
    await onboard.addHaul(FIS, { gearId: ref.vessel.mainGearId ?? 1, startAt: new Date(start.getTime() + 3600_000), endAt: new Date(start.getTime() + 2 * 3600_000), fishId: ref.fish[0].id, catchKg: 8000, lat: -8.63, lon: 13.14 });
    await onboard.recordPosition({ lat: -8.63, lon: 13.14, sogKn: 7.5, fisUid: FIS });
    await onboard.addReading(FIS, { fuelLitres: 4500, beaufort: 3 });
    await onboard.finishFishing(FIS, { tanks: ref.tanks.map((t) => ({ tankId: t.id, fishId: ref.fish[0].id, fillPercent: 40 })), fuelLitres: 3200, logNm: 41, landingPortId: ref.ports[0].id });

    const r = await store.sync(api);
    expect(r, JSON.stringify(await store.syncLog())).toMatchObject({ rejected: 0, offline: false });
    expect(r.applied).toBeGreaterThanOrEqual(crew.length + 6);
    const done = (await store.get("FISHING", FIS))!;
    expect(done.fis_status).toBe("COMPLETED");
    const tanks = await onboard.tankReadings(FIS);
    expect(tanks).toHaveLength(ref.tanks.length);
    // reenvio idempotente: nada pendente, nova sincronização não altera nada
    expect(await store.pendingCount()).toBe(0);
    expect((await store.sync(api)).pushed).toBe(0);
  });
});
