/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Operações de bordo (FPS-RF-005, FPS-RF-002.d): iniciar, lances, leituras, avarias, posições, finalizar.
// Tudo é gravado localmente e enviado na sincronização; as regras são pré-verificadas offline e revalidadas no servidor.
import { finishCheck, riskCheck, startCheck, tankEstimate, type RuleViolation } from "./rules";
import type { LocalStore, Row } from "./store";

export interface Reference {
  vessel: { id: number; name: string; registrationNo: string; crewCapacity: number | null; mainGearId: number | null };
  tanks: { id: number; name: string; volumeM3: number; kgPerM3: number | null; preservation: string }[];
  employees: { id: number; name: string; shortName: string | null; jobCategoryId: number; canBeMaster: boolean }[];
  jobCategories: { id: number; name: string; canBeMaster: boolean }[];
  fish: { id: number; name: string; localName: string | null }[];
  gearTypes: { id: number; code: string | null; name: string }[];
  areas: { id: number; name: string; lat: number; lon: number }[];
  ports: { id: number; name: string }[];
  eventTypes: { id: number; name: string; category: string }[];
  boats: { id: number; name: string }[];
  parameters: Record<string, string>;
}

export class RulesError extends Error {
  constructor(readonly violations: RuleViolation[]) { super(violations.map((v) => `${v.ruleId}: ${v.message}`).join("\n")); }
}

const iso = (d: Date) => d.toISOString();

export class Onboard {
  constructor(private store: LocalStore, private now: () => Date = () => new Date()) {}

  async ref(): Promise<Reference> {
    const keys = ["vessel", "tanks", "employees", "jobCategories", "fish", "gearTypes", "areas", "ports", "eventTypes", "boats", "parameters"] as const;
    const out: Partial<Record<(typeof keys)[number], unknown>> = {};
    for (const k of keys) out[k] = (await this.store.reference(k)) ?? (k === "parameters" ? {} : k === "vessel" ? null : []);
    return out as unknown as Reference;
  }

  private async param(code: string, def: number) {
    const v = Number((await this.ref()).parameters[code]);
    return Number.isFinite(v) && v > 0 ? v : def;
  }

  /** Pescas da embarcação: em curso primeiro, depois as próximas planeadas/pendentes, depois as recentes. */
  async fishingList() {
    const all = await this.store.list("FISHING");
    const order: Record<string, number> = { IN_PROGRESS: 0, PLANNED: 1, PENDING: 2, COMPLETED: 3, CANCELLED: 4 };
    return all.sort((a, b) => (order[a.fis_status as string] - order[b.fis_status as string]) ||
      (order[a.fis_status as string] >= 3 ? -1 : 1) * (Date.parse(a.fis_planned_departure_at as string) - Date.parse(b.fis_planned_departure_at as string)));
  }

  async crew(fisUid: string) { return this.store.list("FISHING_CREW", (r) => r.fsc_fis_uid === fisUid); }

  /**
   * Acrescenta um tripulante à escala antes do início da pesca (FPS-RF-002.e). Se já tinha sido removido, reativa a mesma linha
   * (a escala é única por pesca e empregado). As regras FPL-003/004/012 são verificadas no servidor na sincronização.
   */
  async addCrew(fisUid: string, employeeId: number, jobCategoryId: number) {
    const f = await this.store.get("FISHING", fisUid);
    if (!f || f.fis_status !== "PLANNED") throw new RulesError([{ ruleId: "FPS-RF-002.e", message: "A tripulação só pode ser alterada antes do início da pesca." }]);
    const old = (await this.store.list("FISHING_CREW", (r) => r.fsc_fis_uid === fisUid && Number(r.fsc_emp_id) === employeeId, true))[0];
    if (old && old.fsc_is_deleted !== true) throw new RulesError([{ ruleId: "FPL-003", message: "Este tripulante já está na escala." }]);
    const ref = await this.ref();
    const cap = ref.vessel?.crewCapacity ?? null;
    if (cap !== null && (await this.crew(fisUid)).length >= cap) throw new RulesError([{ ruleId: "FPL-011", message: `A lotação da embarcação é de ${cap} pessoas.` }]);
    // os pontos de quinhão por defeito da categoria são atribuídos pelo servidor
    if (old) return void (await this.store.update("FISHING_CREW", String(old.fsc_uid), { fsc_is_deleted: false, fsc_ejc_id: jobCategoryId, fsc_present: null, fsc_absence_reason: null }));
    await this.store.insert("FISHING_CREW", { fsc_fis_uid: fisUid, fsc_emp_id: employeeId, fsc_ejc_id: jobCategoryId, fsc_is_planned: false, fsc_present: null });
  }

  /** Retira um tripulante da escala antes do início da pesca. */
  async removeCrew(fisUid: string, fscUid: string) {
    const f = await this.store.get("FISHING", fisUid);
    if (!f || f.fis_status !== "PLANNED") throw new RulesError([{ ruleId: "FPS-RF-002.e", message: "A tripulação só pode ser alterada antes do início da pesca." }]);
    await this.store.remove("FISHING_CREW", fscUid);
  }
  async visitors(fisUid: string) { return this.store.list("FISHING_VISITOR", (r) => r.fsv_fis_uid === fisUid); }
  async boats(fisUid: string) { return this.store.list("FISHING_SUPPORT_BOATS", (r) => r.fsb_fis_uid === fisUid); }
  async operations(fisUid: string) { return (await this.store.list("FISHING_OPERATION", (r) => r.fop_fis_uid === fisUid)).sort((a, b) => Number(a.fop_seq_no) - Number(b.fop_seq_no)); }
  async details(fisUid: string) { return (await this.store.list("FISHING_DETAILS", (r) => r.fsd_fis_uid === fisUid)).sort((a, b) => String(a.fsd_recorded_at).localeCompare(String(b.fsd_recorded_at))); }
  async tankReadings(fisUid: string) { return this.store.list("FISHING_TANKS_VOLUMES", (r) => r.ftv_fis_uid === fisUid); }

  /** Pré-verificação do início (FPL-013/011/015) com as presenças indicadas. */
  async checkStart(fishing: Row, presences: Record<number, boolean | null>, authorization?: string): Promise<RuleViolation[]> {
    const ref = await this.ref();
    const cats = new Map(ref.jobCategories.map((c) => [c.id, c.canBeMaster]));
    const crew = (await this.crew(String(fishing.fis_uid))).map((c) => ({
      employeeId: Number(c.fsc_emp_id), canBeMaster: cats.get(Number(c.fsc_ejc_id)) ?? false,
      present: presences[Number(c.fsc_emp_id)] ?? (c.fsc_present as boolean | null) ?? null,
    }));
    const v = startCheck(crew, (await this.visitors(String(fishing.fis_uid))).length, ref.vessel?.crewCapacity ?? null, await this.param("FPS_MIN_CREW", 1));
    if (fishing.fis_status !== "PLANNED") v.unshift({ ruleId: "FPS-STATE", message: `Uma pesca ${String(fishing.fis_status)} não pode ser iniciada.` });
    return [...v, ...riskCheck(fishing.fis_risk_level as string | null, authorization)];
  }

  async startFishing(fisUid: string, input: { presences: Record<number, boolean>; absenceReasons?: Record<number, string>; fuelLitres: number; engineHours?: number; authorization?: string; at?: Date; lat?: number; lon?: number }) {
    const f = await this.store.get("FISHING", fisUid);
    if (!f) throw new Error("Pesca inexistente no tablet.");
    const v = await this.checkStart(f, input.presences, input.authorization);
    if (!(input.fuelLitres >= 0)) v.push({ ruleId: "FPL-014", message: "Indique o gasóleo a bordo à partida." });
    if (v.length) throw new RulesError(v);
    const at = iso(input.at ?? this.now());
    for (const c of await this.crew(fisUid)) {
      const present = input.presences[Number(c.fsc_emp_id)];
      await this.store.update("FISHING_CREW", String(c.fsc_uid), { fsc_present: present, fsc_boarded_at: present ? at : null, fsc_absence_reason: present ? null : input.absenceReasons?.[Number(c.fsc_emp_id)] ?? "Faltou" });
    }
    await this.store.insert("FISHING_DETAILS", { fsd_fis_uid: fisUid, fsd_recorded_at: at, fsd_phase: "DEPARTURE", fsd_fuel_level_l: input.fuelLitres, fsd_engine_hours: input.engineHours ?? null, fsd_log_nm: 0, fsd_latitude: input.lat ?? null, fsd_longitude: input.lon ?? null });
    await this.store.update("FISHING", fisUid, { fis_status: "IN_PROGRESS", fis_actual_departure_at: at, ...(input.authorization ? { fis_remarks: `Autorização com risco vermelho: ${input.authorization}` } : {}) });
  }

  async addHaul(fisUid: string, h: { gearId: number; areaId?: number | null; startAt: Date; endAt?: Date | null; fishId?: number | null; catchKg: number; lat?: number; lon?: number; result?: "SUCCESS" | "EMPTY" | "GEAR_DAMAGE" | "ABORTED" }) {
    if (h.endAt && h.endAt <= h.startAt) throw new RulesError([{ ruleId: "FPS-RF-005", message: "O fim do lance tem de ser posterior ao início." }]);
    const seq = Math.max(0, ...(await this.operations(fisUid)).map((o) => Number(o.fop_seq_no))) + 1;
    return this.store.insert("FISHING_OPERATION", {
      fop_fis_uid: fisUid, fop_seq_no: seq, fop_fgt_id: h.gearId, fop_fia_id: h.areaId ?? null, fop_start_at: iso(h.startAt), fop_end_at: h.endAt ? iso(h.endAt) : null,
      fop_start_lat: h.lat ?? null, fop_start_lon: h.lon ?? null, fop_main_fsh_id: h.fishId ?? null, fop_estimated_catch_kg: h.catchKg, fop_result: h.result ?? "SUCCESS",
    });
  }

  /** Leitura no mar: combustível, horas de motor, estado do mar observado. */
  async addReading(fisUid: string, r: { fuelLitres?: number | null; engineHours?: number | null; logNm?: number | null; beaufort?: number | null; remarks?: string; lat?: number; lon?: number }) {
    return this.store.insert("FISHING_DETAILS", {
      fsd_fis_uid: fisUid, fsd_recorded_at: iso(this.now()), fsd_phase: "AT_SEA", fsd_fuel_level_l: r.fuelLitres ?? null, fsd_engine_hours: r.engineHours ?? null,
      fsd_log_nm: r.logNm ?? null, fsd_obs_beaufort: r.beaufort ?? null, fsd_remarks: r.remarks ?? null, fsd_latitude: r.lat ?? null, fsd_longitude: r.lon ?? null,
    });
  }

  /** Avaria ou incidente a bordo (FPS-RF-001.d); no servidor altera o estado da embarcação (FPL-019). */
  async reportEvent(e: { typeId: number; description: string; fisUid?: string | null; lat?: number; lon?: number }) {
    const ref = await this.ref();
    const t = ref.eventTypes.find((x) => x.id === e.typeId);
    if (!t) throw new RulesError([{ ruleId: "FPS-RF-001.d", message: "A bordo só podem ser registadas avarias e incidentes." }]);
    if (!e.description.trim()) throw new RulesError([{ ruleId: "FPS-RF-001.d", message: "Descreva a ocorrência." }]);
    return this.store.insert("VESSEL_EVENTS", {
      vse_vsl_id: ref.vessel.id, vse_vet_id: e.typeId, vse_description: e.description.trim(), vse_status: "IN_PROGRESS", vse_start_at: iso(this.now()),
      vse_fis_uid: e.fisUid ?? null, vse_latitude: e.lat ?? null, vse_longitude: e.lon ?? null, vse_cost_class: "OPEX",
    });
  }

  /** Posição GPS (amostragem pelo parâmetro FPS_POSITION_SAMPLE_MIN). */
  async recordPosition(p: { lat: number; lon: number; sogKn?: number | null; cogDeg?: number | null; fisUid?: string | null }) {
    const ref = await this.ref();
    return this.store.insert("VESSEL_POSITION", { vpo_vsl_id: ref.vessel.id, vpo_fis_uid: p.fisUid ?? null, vpo_recorded_at: iso(this.now()), vpo_latitude: p.lat, vpo_longitude: p.lon, vpo_sog_kn: p.sogKn ?? null, vpo_cog_deg: p.cogDeg ?? null, vpo_source: "TABLET_GPS" }, `pos-${this.now().getTime()}`);
  }
  async positionIntervalMinutes() { return this.param("FPS_POSITION_SAMPLE_MIN", 10); }

  /** Estimativa por porão para mostrar no ecrã de finalização (FPL-020). */
  async estimate(fills: { tankId: number; fillPercent: number }[]) {
    const ref = await this.ref();
    const boxKg = await this.param("FPS_BOX_NOMINAL_KG", 25);
    return fills.map((f) => {
      const t = ref.tanks.find((x) => x.id === f.tankId);
      if (!t) throw new RulesError([{ ruleId: "FPL-020", message: `Porão ${f.tankId} desconhecido.` }]);
      return { tankId: f.tankId, ...tankEstimate(t.volumeM3, f.fillPercent, t.kgPerM3 ?? 0, boxKg) };
    });
  }

  async finishFishing(fisUid: string, input: { tanks: { tankId: number; fishId: number; fillPercent: number }[]; fuelLitres: number | null; logNm?: number | null; engineHours?: number | null; landingPortId: number; boatBoxes?: Record<string, number>; at?: Date }) {
    const f = await this.store.get("FISHING", fisUid);
    if (!f) throw new Error("Pesca inexistente no tablet.");
    const at = iso(input.at ?? this.now());
    const v = finishCheck(input.fuelLitres, true, f.fis_actual_departure_at as string | null, at);
    if (f.fis_status !== "IN_PROGRESS") v.unshift({ ruleId: "FPS-STATE", message: "Só pescas em curso podem ser finalizadas." });
    if (input.tanks.some((t) => t.fillPercent < 0 || t.fillPercent > 100)) v.push({ ruleId: "FPL-020", message: "O enchimento tem de estar entre 0 e 100%." });
    if (v.length) throw new RulesError(v);
    const est = await this.estimate(input.tanks);
    const existing = await this.tankReadings(fisUid);
    for (const [i, t] of input.tanks.entries()) {
      const e = est[i];
      const values = { ftv_fill_percent: t.fillPercent, ftv_estimated_volume_m3: e.volumeM3, ftv_estimated_weight_kg: e.weightKg, ftv_estimated_boxes: e.boxes, ftv_recorded_at: at };
      const prev = existing.find((x) => Number(x.ftv_vtd_id) === t.tankId && Number(x.ftv_fsh_id) === t.fishId);
      if (prev) await this.store.update("FISHING_TANKS_VOLUMES", String(prev.ftv_uid), values);
      else await this.store.insert("FISHING_TANKS_VOLUMES", { ftv_fis_uid: fisUid, ftv_vtd_id: t.tankId, ftv_fsh_id: t.fishId, ...values });
    }
    const mainFish = Number(f.fis_target_fsh_id ?? input.tanks[0]?.fishId ?? 0) || null;
    for (const [fsbUid, boxes] of Object.entries(input.boatBoxes ?? {}))
      if (boxes > 0 && mainFish) await this.store.insert("FISHING_PRODUCTION_ALLOCATIONS", { fpa_fis_uid: fisUid, fpa_allocation_type: "SUPPORT_BOAT", fpa_fsb_uid: fsbUid, fpa_fsh_id: mainFish, fpa_boxes: boxes });
    await this.store.insert("FISHING_DETAILS", { fsd_fis_uid: fisUid, fsd_recorded_at: at, fsd_phase: "ARRIVAL", fsd_fuel_level_l: input.fuelLitres, fsd_engine_hours: input.engineHours ?? null, fsd_log_nm: input.logNm ?? null });
    for (const c of await this.crew(fisUid)) if (c.fsc_present === true && !c.fsc_disembarked_at) await this.store.update("FISHING_CREW", String(c.fsc_uid), { fsc_disembarked_at: at });
    await this.store.update("FISHING", fisUid, { fis_status: "COMPLETED", fis_actual_return_at: at, fis_landing_por_id: input.landingPortId });
  }
}
