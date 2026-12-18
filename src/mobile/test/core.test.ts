/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { OfflineError, type Mutation, type MutationResult, type PullResponse, type SyncApi } from "../src/core/api";
import { Onboard, RulesError } from "../src/core/onboard";
import { finishCheck, offlineSessionValid, riskCheck, startCheck, tankEstimate } from "../src/core/rules";
import { LocalStore, type Row } from "../src/core/store";
import { uuidv7 } from "../src/core/uuid";
import { memDb } from "./memdb";

const vectors = JSON.parse(readFileSync(new URL("../../../tests/vectors/domain-vectors.json", import.meta.url), "utf8"));

describe("regras de bordo — paridade com HortoGest.Domain (vetores partilhados)", () => {
  it("estimativa dos porões FPL-020 com arredondamento do .NET", () => {
    for (const c of vectors.tankEstimate) {
      const r = tankEstimate(c.volumeM3, c.fillPercent, c.kgPerM3, c.boxKg);
      expect([r.volumeM3, r.weightKg, r.boxes]).toEqual([c.vol, c.kg, c.boxes]);
    }
    expect(() => tankEstimate(10, 101, 800, 25)).toThrow(/FPL-020/);
  });
  it("condições de início FPL-013/011", () => {
    for (const c of vectors.fishingStart) {
      const crew = c.crew.map(([employeeId, canBeMaster, present]: [number, boolean, boolean | null]) => ({ employeeId, canBeMaster, present }));
      expect([...new Set(startCheck(crew, c.visitors, c.capacity, c.minCrew).map((v) => v.ruleId))]).toEqual(c.rules);
    }
  });
  it("finalização FPL-014, risco FPL-015 e sessão offline PLTR-002", () => {
    expect(finishCheck(3000, true, "2026-10-20T05:00:00Z", "2026-10-20T18:00:00Z")).toEqual([]);
    expect(finishCheck(null, true, "2026-10-20T05:00:00Z", "2026-10-20T04:00:00Z").length).toBe(2);
    expect(riskCheck("RED", " ")).toHaveLength(1);
    expect(riskCheck("RED", "autorizado pelo gestor")).toHaveLength(0);
    const now = new Date("2026-10-20T12:00:00Z");
    expect(offlineSessionValid("2026-10-18T13:00:00Z", 72, now)).toBe(true);
    expect(offlineSessionValid("2026-10-17T11:00:00Z", 72, now)).toBe(false);
    expect(offlineSessionValid(null, 72, now)).toBe(false);
  });
  it("UUID v7 ordenável no tempo", () => {
    const a = uuidv7(1_700_000_000_000), b = uuidv7(1_700_000_000_001);
    expect(a).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
    expect(a < b).toBe(true);
  });
});

/** Servidor falso: aplica as mutações com versões, pode recusar ou entrar em conflito. */
class FakeServer implements SyncApi {
  rows = new Map<string, Row>();
  log: { chgId: number; table: string; key: string }[] = [];
  received: Mutation[][] = [];
  offline = false;
  decide: (m: Mutation) => "APPLIED" | "CONFLICT" | "REJECTED" = () => "APPLIED";
  private pk = (t: string) => ({ FISHING: "fis_uid", FISHING_CREW: "fsc_uid", FISHING_DETAILS: "fsd_uid", FISHING_OPERATION: "fop_uid", FISHING_TANKS_VOLUMES: "ftv_uid", VESSEL_EVENTS: "vse_uid", VESSEL_POSITION: "vpo_id", FISHING_PRODUCTION_ALLOCATIONS: "fpa_uid" } as Record<string, string>)[t];
  private pre = (t: string) => this.pk(t).split("_")[0];

  seed(table: string, row: Row) {
    const key = String(row[this.pk(table)]);
    this.rows.set(`${table}/${key}`, { ...row, [`${this.pre(table)}_row_version`]: 1 });
    this.log.push({ chgId: this.log.length + 1, table, key });
  }
  serverEdit(table: string, key: string, changes: Row) {
    const r = this.rows.get(`${table}/${key}`)!;
    this.rows.set(`${table}/${key}`, { ...r, ...changes, [`${this.pre(table)}_row_version`]: (r[`${this.pre(table)}_row_version`] as number) + 1 });
    this.log.push({ chgId: this.log.length + 1, table, key });
  }
  async push(ms: Mutation[]): Promise<MutationResult[]> {
    if (this.offline) throw new OfflineError("rede");
    this.received.push(ms);
    return ms.map((m) => {
      const id = `${m.table}/${m.key}`;
      const cur = this.rows.get(id);
      const status = this.decide(m);
      if (status === "REJECTED") return { mutationUid: m.mutationUid, status, serverVersion: null, row: cur ?? null, ruleViolations: [{ ruleId: "FPL-013", message: "recusado" }], conflicts: [] };
      const vcol = `${this.pre(m.table)}_row_version`;
      let changed: Row = { ...m.changed, ...(m.op === "D" ? { [`${this.pre(m.table)}_is_deleted`]: true } : {}) };   // eliminação lógica, como o SyncService
      const conflicts: string[] = [];
      if (status === "CONFLICT" && cur) { for (const k of Object.keys(changed)) { conflicts.push(k); delete changed[k]; } }
      // merge a três vias como o SyncService: versão diferente → só passam os campos que o servidor não mudou desde a base
      if (cur && m.op === "U" && m.baseVersion !== null && m.baseVersion !== cur[vcol])
        for (const k of Object.keys(changed)) if ((m.base?.[k] ?? null) !== (cur[k] ?? null) && changed[k] !== cur[k]) { conflicts.push(k); delete changed[k]; }
      const key = m.table === "VESSEL_POSITION" ? String(this.rows.size + 1000) : m.key;
      const next = { ...(cur ?? {}), ...changed, [this.pk(m.table)]: m.table === "VESSEL_POSITION" ? Number(key) : m.key, [vcol]: ((cur?.[vcol] as number) ?? 0) + 1 };
      this.rows.set(`${m.table}/${key}`, next);
      this.log.push({ chgId: this.log.length + 1, table: m.table, key });
      return { mutationUid: m.mutationUid, status: conflicts.length ? "CONFLICT" : status, serverVersion: next[vcol] as number, row: next, ruleViolations: [], conflicts };
    });
  }
  async pull(since: number, limit = 500): Promise<PullResponse> {
    if (this.offline) throw new OfflineError("rede");
    const items = this.log.filter((l) => l.chgId > since).slice(0, limit);
    return { changes: items.map((l) => ({ chgId: l.chgId, table: l.table, op: "U", row: this.rows.get(`${l.table}/${l.key}`)! })), nextSince: items.at(-1)?.chgId ?? since, hasMore: this.log.filter((l) => l.chgId > since).length > limit };
  }
  async reference() {
    return {
      vessel: { id: 1, name: "Hortomar I", registrationNo: "LDA-1234-PC", crewCapacity: 5, mainGearId: 1 },
      tanks: [{ id: 10, name: "Porão 1", volumeM3: 16, kgPerM3: 800, preservation: "ICE" }, { id: 11, name: "Porão 2", volumeM3: 8, kgPerM3: 800, preservation: "ICE" }],
      employees: [], jobCategories: [{ id: 1, name: "Mestre", canBeMaster: true }, { id: 4, name: "Marinheiro", canBeMaster: false }],
      fish: [{ id: 1, name: "Carapau" }], gearTypes: [{ id: 1, name: "Cerco" }], areas: [], ports: [{ id: 1, name: "Luanda" }],
      eventTypes: [{ id: 5, name: "Avaria", category: "BREAKDOWN" }], boats: [], parameters: { FPS_MIN_CREW: "3", FPS_BOX_NOMINAL_KG: "25" },
    };
  }
}

const FIS = "01926000-0000-7000-8000-0000000f0101";
async function setup() {
  const server = new FakeServer();
  server.seed("FISHING", { fis_uid: FIS, fis_code: "P-2026-0047", fis_status: "PLANNED", fis_vsl_id: 1, fis_risk_level: "GREEN", fis_planned_departure_at: "2026-10-21T04:30:00Z", fis_target_fsh_id: 1, fis_remarks: null });
  for (const [i, cat] of [[1, 1], [2, 4], [3, 4], [4, 4]]) server.seed("FISHING_CREW", { fsc_uid: `crew-${i}`, fsc_fis_uid: FIS, fsc_emp_id: i, fsc_ejc_id: cat, fsc_present: null });
  let t = Date.parse("2026-10-21T04:40:00Z");
  const now = () => new Date((t += 60_000));
  const store = new LocalStore(await memDb(), now);
  await store.refreshReference(server);
  await store.sync(server);
  return { server, store, onboard: new Onboard(store, now) };
}

describe("armazenamento local e sincronização (PLT-RF-007)", () => {
  it("pull inicial e alterações locais com base para o merge a três vias", async () => {
    const { store, server } = await setup();
    expect((await store.list("FISHING_CREW")).length).toBe(4);
    await store.update("FISHING", FIS, { fis_remarks: "Gelo extra" });
    await store.update("FISHING", FIS, { fis_remarks: "Gelo extra e isco" });     // junta-se à mutação anterior
    expect(await store.pendingCount()).toBe(1);
    await store.sync(server);
    const m = server.received.at(-1)![0];
    expect(m).toMatchObject({ table: "FISHING", op: "U", baseVersion: 1, changed: { fis_remarks: "Gelo extra e isco" }, base: { fis_remarks: null } });
    expect(await store.pendingCount()).toBe(0);
    expect((await store.get("FISHING", FIS))!.fis_row_version).toBe(2);
  });

  it("sem rede as mutações ficam na fila e são enviadas depois", async () => {
    const { store, server } = await setup();
    server.offline = true;
    await store.update("FISHING_CREW", "crew-1", { fsc_present: true });
    const r = await store.sync(server);
    expect(r.offline).toBe(true);
    expect(await store.pendingCount()).toBe(1);
    server.offline = false;
    expect((await store.sync(server)).applied).toBe(1);
  });

  it("conflito: o servidor prevalece e fica registado para o mestre (PLTR-005)", async () => {
    const { store, server } = await setup();
    server.serverEdit("FISHING", FIS, { fis_remarks: "Do escritório" });
    await store.update("FISHING", FIS, { fis_remarks: "Do tablet" });
    server.decide = () => "CONFLICT";
    const r = await store.sync(server);
    expect(r.conflicts).toBe(1);
    expect((await store.get("FISHING", FIS))!.fis_remarks).toBe("Do escritório");
    expect((await store.syncLog(true))[0]).toMatchObject({ status: "CONFLICT", detail: { conflicts: ["fis_remarks"] } });
  });

  it("mutação recusada reverte para os dados do servidor; inserção recusada é removida", async () => {
    const { store, server } = await setup();
    await store.update("FISHING", FIS, { fis_status: "IN_PROGRESS" });
    const k = await store.insert("FISHING_DETAILS", { fsd_fis_uid: FIS, fsd_phase: "AT_SEA", fsd_recorded_at: "2026-10-21T06:00:00Z" });
    server.decide = () => "REJECTED";
    expect((await store.sync(server)).rejected).toBe(2);
    expect((await store.get("FISHING", FIS))!.fis_status).toBe("PLANNED");
    expect(await store.get("FISHING_DETAILS", k)).toBeNull();
    expect((await store.syncLog()).map((l) => l.detail.violations[0].ruleId)).toEqual(["FPL-013", "FPL-013"]);
  });

  it("alterações do servidor recebidas com alterações locais pendentes são reaplicadas (rebase)", async () => {
    const { store, server } = await setup();
    server.offline = true;
    await store.update("FISHING", FIS, { fis_remarks: "local" });
    await store.sync(server);
    server.offline = false;
    server.serverEdit("FISHING", FIS, { fis_planned_departure_at: "2026-10-21T05:00:00Z" });
    await store.pull(server, { pushed: 0, applied: 0, conflicts: 0, rejected: 0, pulled: 0, offline: false });
    const f = (await store.get("FISHING", FIS))!;
    expect(f).toMatchObject({ fis_remarks: "local", fis_planned_departure_at: "2026-10-21T05:00:00Z" });
    expect(await store.pendingCount()).toBe(1);
  });
});

describe("operações de bordo (FPS-RF-005)", () => {
  it("ciclo completo: início, lance, posição, avaria, fim — ordem causal preservada", async () => {
    const { store, server, onboard } = await setup();
    const f = (await store.get("FISHING", FIS))!;
    const v = await onboard.checkStart(f, { 1: true, 2: true, 3: false, 4: null });
    expect(v.map((x) => x.ruleId)).toEqual(["FPL-013", "FPL-013"]);          // só 2 presentes e uma por confirmar
    await expect(onboard.startFishing(FIS, { presences: { 1: true, 2: true, 3: false, 4: false }, fuelLitres: 4800 })).rejects.toBeInstanceOf(RulesError);

    await onboard.startFishing(FIS, { presences: { 1: true, 2: true, 3: true, 4: false }, fuelLitres: 4800, engineHours: 12600 });
    await onboard.addHaul(FIS, { gearId: 1, startAt: new Date("2026-10-21T08:00:00Z"), endAt: new Date("2026-10-21T09:00:00Z"), fishId: 1, catchKg: 9000 });
    await onboard.recordPosition({ lat: -8.6, lon: 13.1, fisUid: FIS });
    await onboard.reportEvent({ typeId: 5, description: "Avaria no guincho", fisUid: FIS });
    await expect(onboard.reportEvent({ typeId: 3, description: "manutenção" })).rejects.toThrow(/avarias e incidentes/);
    const est = await onboard.estimate([{ tankId: 10, fillPercent: 50 }]);
    expect(est[0]).toMatchObject({ volumeM3: 8, weightKg: 6400, boxes: 256 });
    await onboard.finishFishing(FIS, { tanks: [{ tankId: 10, fishId: 1, fillPercent: 50 }, { tankId: 11, fishId: 1, fillPercent: 25 }], fuelLitres: 3100, logNm: 44, landingPortId: 1 });

    const r = await store.sync(server);
    expect(r).toMatchObject({ rejected: 0, conflicts: 0 });                 // início e fim offline na mesma linha não entram em conflito
    const order = server.received.flat().map((m) => `${m.table}:${m.op}`);
    expect(order.indexOf("FISHING_CREW:U")).toBeLessThan(order.indexOf("FISHING:U"));
    expect(order.filter((o) => o === "FISHING:U")).toHaveLength(2);           // início e fim (não fundidos — há mutações pelo meio)
    expect(order.at(-1)).toBe("FISHING:U");
    const fin = server.rows.get(`FISHING/${FIS}`)!;
    expect(fin).toMatchObject({ fis_status: "COMPLETED", fis_landing_por_id: 1 });
    expect([...server.rows.values()].filter((x) => x.ftv_fis_uid === FIS).map((x) => x.ftv_estimated_weight_kg)).toEqual([6400, 1600]);
    expect(await store.list("VESSEL_POSITION")).toHaveLength(0);              // posições só de envio
    expect((await onboard.fishingList())[0].fis_status).toBe("COMPLETED");
    await expect(onboard.finishFishing(FIS, { tanks: [], fuelLitres: 1, landingPortId: 1 })).rejects.toThrow(/FPS-STATE/);
  });

  it("escala a bordo: acrescentar, remover e voltar a acrescentar antes do início (FPS-RF-002.e)", async () => {
    const { store, server, onboard } = await setup();
    await expect(onboard.addCrew(FIS, 2, 4)).rejects.toThrow(/já está na escala/);
    await onboard.removeCrew(FIS, "crew-4");
    expect((await onboard.crew(FIS)).map((c) => c.fsc_emp_id)).toEqual([1, 2, 3]);
    await onboard.addCrew(FIS, 7, 4);                                         // novo tripulante: inserção local
    await onboard.addCrew(FIS, 4, 4);                                         // volta a entrar: reativa a mesma linha
    expect((await onboard.crew(FIS)).map((c) => Number(c.fsc_emp_id)).sort()).toEqual([1, 2, 3, 4, 7]);
    await expect(onboard.addCrew(FIS, 8, 4)).rejects.toThrow(/FPL-011/);     // lotação 5
    const r = await store.sync(server);
    expect(r).toMatchObject({ rejected: 0, conflicts: 0 });
    const ops = server.received.flat().filter((m) => m.table === "FISHING_CREW").map((m) => m.op);
    expect(ops).toEqual(["D", "I", "U"]);
    expect([...server.rows.values()].find((x) => x.fsc_emp_id === 7)).toMatchObject({ fsc_is_planned: false, fsc_fis_uid: FIS });
    await onboard.startFishing(FIS, { presences: { 1: true, 2: true, 3: true, 4: true, 7: true }, fuelLitres: 4000 });
    await expect(onboard.removeCrew(FIS, "crew-1")).rejects.toThrow(/antes do início/);
  });

  it("risco vermelho exige autorização (FPL-015)", async () => {
    const { store, server, onboard } = await setup();
    server.serverEdit("FISHING", FIS, { fis_risk_level: "RED" });
    await store.sync(server);
    const all = { 1: true, 2: true, 3: true, 4: true };
    await expect(onboard.startFishing(FIS, { presences: all, fuelLitres: 4000 })).rejects.toThrow(/FPL-015/);
    await onboard.startFishing(FIS, { presences: all, fuelLitres: 4000, authorization: "Gestor por rádio às 04:20" });
    expect((await store.get("FISHING", FIS))!.fis_remarks).toMatch(/Gestor por rádio/);
  });
});

describe("sessão offline por PIN (PLTR-002)", () => {
  it("desbloqueia dentro da janela, expira depois e apaga o PIN após 5 falhas", async () => {
    const { OfflineSession } = await import("../src/core/session");
    const { createHash } = await import("node:crypto");
    const kv = new Map<string, string>();
    let now = new Date("2026-10-20T06:00:00Z");
    const s = new OfflineSession({ get: async (k) => kv.get(k) ?? null, set: async (k, v) => { if (v === null) kv.delete(k); else kv.set(k, v); } },
      async (x) => createHash("sha256").update(x).digest("hex"), () => now);
    await s.markOnlineAuth("mestre", "José Kiala");
    await expect(s.setPin("12")).rejects.toThrow();
    await s.setPin("2468");
    expect(kv.get("session.pin")).not.toContain("2468");
    expect(await s.unlock("2468", 72)).toBe("OK");
    expect(await s.unlock("0000", 72)).toBe("WRONG_PIN");
    now = new Date("2026-10-23T07:00:00Z");
    expect(await s.unlock("2468", 72)).toBe("EXPIRED");
    now = new Date("2026-10-21T06:00:00Z");
    for (let i = 0; i < 5; i++) await s.unlock("1111", 72);
    expect(await s.unlock("2468", 72)).toBe("NO_PIN");
  });
});

describe("empresa do dispositivo (multi-empresa, ADR-025)", () => {
  it("valida o código, guarda a empresa e só muda de empresa sem pendentes (apaga os dados locais)", async () => {
    const { chooseTenant, currentTenant } = await import("../../shared/core/tenant");
    const { OfflineSession } = await import("../src/core/session");
    const { ApiError } = await import("../src/core/api");
    const store = new LocalStore(await memDb());
    const kvData = new Map<string, string>();
    const session = new OfflineSession({ get: async (k) => kvData.get(k) ?? null, set: async (k, v) => { if (v === null) kvData.delete(k); else kvData.set(k, v); } }, async (x) => x);
    let tokens: unknown = { accessToken: "a" };
    const known: Record<string, { code: string; name: string; status: string }> = {
      hortomar: { code: "hortomar", name: "Hortomar", status: "ACTIVE" }, pescangola: { code: "pescangola", name: "Pescangola", status: "ACTIVE" },
      parada: { code: "parada", name: "Parada", status: "SUSPENDED" },
    };
    let header: string | null = null;
    const api = {
      tenantInfo: async (c: string) => { if (!known[c]) throw new ApiError(404, "x"); return { ...known[c], logoUrl: "/logo.svg", hasLogo: false, primaryColor: null }; },
      setTenant: (c: string | null) => { header = c; },
    } as never;
    const deps = { store, api, session, tokens: { load: async () => tokens as never, save: async (t: unknown) => { tokens = t; } } };

    await expect(chooseTenant(deps, "X")).rejects.toThrow(/inválido/);
    await expect(chooseTenant(deps, "naoexiste")).rejects.toThrow(/desconhecida/);
    await expect(chooseTenant(deps, "parada")).rejects.toThrow(/suspensa/);
    expect((await chooseTenant(deps, " Hortomar ")).code).toBe("hortomar");
    expect(header).toBe("hortomar");
    expect((await currentTenant(store))?.name).toBe("Hortomar");

    await store.insert("VESSEL_EVENTS", { vse_vsl_id: 1, vse_description: "teste" });
    await expect(chooseTenant(deps, "pescangola")).rejects.toThrow(/por sincronizar/);
    expect(header).toBe("hortomar");
    await store.wipe(["apiUrl", "tenant", "tenant.info"]);           // (como depois de sincronizar tudo)
    await session.markOnlineAuth("mestre", "Mestre");
    await chooseTenant(deps, "pescangola");
    expect(header).toBe("pescangola");
    expect(await session.user()).toBeNull();                          // sessão e tokens da empresa anterior apagados
    expect(tokens).toBeNull();
    expect(await store.list("VESSEL_EVENTS")).toHaveLength(0);
  });
});
