/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Teste de contrato do POS contra a API real (só corre com HORTOGEST_URL — tools/pos-contract.sh).
// POS de demonstração "POS Doca 1" (aprovado) e utilizadora "vendedora"; supervisor "direcao" com PIN 1357 (DemoSeeder).
import { createHmac } from "node:crypto";
import { describe, expect, it } from "vitest";
import { ApiClient, type Tokens, type TokenStore } from "../../shared/core/api";
import { LocalStore } from "../../shared/core/store";
import { PosEngine } from "../src/core/pos";
import { memDb } from "./memdb";

const URL_ = process.env.HORTOGEST_URL;
const PASSWORD = process.env.HORTOGEST_DEMO_PASSWORD ?? "";   // definida pelo script de contrato (ou no .env)
const TENANT = process.env.HORTOGEST_TENANT ?? "hortomar";   // empresa (X-Tenant, ADR-020)
const DEVICE = "01926000-0000-7000-8000-00000000d002";
const MAMAZE = "01926000-0000-7000-8000-00000000b001";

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

describe.skipIf(!URL_ || !PASSWORD)("contrato do POS com a API real", () => {
  it("vende com e sem rede, recebe dívida e fecha a caixa — o servidor aceita tudo com a mesma cadeia de hash", { timeout: 120_000 }, async () => {
    const post = (path: string, body: unknown, token?: string) => fetch(URL_ + path, { method: "POST", headers: { "Content-Type": "application/json", "X-Tenant": TENANT, ...(token ? { Authorization: `Bearer ${token}` } : {}) }, body: JSON.stringify(body) });
    const first = await post("/auth/login", { username: "vendedora", password: PASSWORD });
    let key = process.env.VENDEDORA_TOTP_KEY ?? "";
    if (first.ok) {
      const tok = ((await first.json()) as { accessToken: string }).accessToken;
      key = ((await (await fetch(URL_ + "/auth/2fa", { headers: { Authorization: `Bearer ${tok}`, "X-Tenant": TENANT } })).json()) as { sharedKey: string }).sharedKey;
      expect((await post("/auth/2fa/enable", { code: totp(key) }, tok)).ok).toBe(true);
    }
    const api = new ApiClient(URL_!, DEVICE, new MemTokens(), fetch, TENANT);
    expect((await api.tenantInfo(TENANT)).status).toBe("ACTIVE");
    await api.login("vendedora", PASSWORD, totp(key, Date.now() + 30_000));
    const me = await api.me();
    expect((await api.deviceStatus()).status).toBe("ACTIVE");

    const db = await memDb();
    const store = new LocalStore(db);
    const pos = new PosEngine(db, store, DEVICE);
    await pos.init();
    const r0 = await pos.sync(api);
    expect(r0.error).toBeUndefined();
    const ref = pos.reference;
    expect(ref.series.filter((s) => s.contingency)).toHaveLength(3);                 // séries do POS criadas na 1.ª sincronização
    expect(ref.supervisors.map((s) => s.username)).toContain("direcao");
    const lot = ref.landings[0].uid;
    const ctxOn = { userId: me.id, userName: me.displayName, online: true };
    const ctxOff = { ...ctxOn, online: false };

    await pos.openCash(ctxOn, 20000, lot);
    const fr = await pos.sell({ docType: "FR", landingUid: lot, lines: [{ productId: 1, quantity: 2 }] }, ctxOn);
    // sem rede: série de contingência, preço abaixo do mínimo autorizado offline pelo PIN do supervisor (hash PBKDF2 gerado pelo .NET)
    const cont = await pos.sell({ docType: "FR", landingUid: lot, lines: [{ productId: 1, quantity: 1, unitPrice: 29000, supervisor: { username: "direcao", pin: "1357" } }] }, ctxOff);
    expect(cont.contingency).toBe(true);
    expect(cont.lines[0].approvedBy).toBe(ref.supervisors.find((s) => s.username === "direcao")!.id);
    const ft = await pos.sell({ docType: "FT", landingUid: lot, buyerUid: MAMAZE, lines: [{ productId: 3, quantity: 2 }] }, ctxOn);
    const rc = await pos.receive(MAMAZE, 50000, "NU", null, ctxOn);
    await pos.cashMovement("OUT", 5000, "Gelo para o lote");
    const expected = (await pos.cashSummary())!.expected;
    expect(expected).toBe(20000 + fr.totals.gross + cont.totals.gross + 50000 - 5000);
    await pos.closeCashSession(expected, "");

    const r = await pos.sync(api);
    expect(r, JSON.stringify(await store.syncLog())).toMatchObject({ rejected: 0, offline: false });
    for (const d of [fr, cont, ft, rc]) {
      const j = (await pos.doc(d.uid))!;
      expect(j.status, d.documentNo).toBe("ACCEPTED");
      expect(j.serverHash, `cadeia de ${d.documentNo}`).toBe(d.chainHash);           // paridade TS ↔ .NET da cadeia de integridade
      expect(j.serverSignature).toMatch(/^[\w-]+\.[\w-]+\.[\w-]+$/);                  // JWS do servidor
    }
    const css = (await store.list("CASH_SESSION"))[0];
    expect(Number(css.css_expected_cash)).toBe(expected);                             // recalculado pelo servidor
    expect(Number(css.css_difference)).toBe(0);
    // depois de fechar a caixa o POS já não aceita vendas a dinheiro
    const next = await pos.sell({ docType: "FR", landingUid: lot, lines: [{ productId: 1, quantity: 1 }] }, ctxOn).catch((e) => e);
    expect(String(next.message ?? "")).toMatch(/FSS-RF-010/);                         // caixa fechada: não vende a dinheiro
    expect(await store.pendingCount()).toBe(0);
  });
});
