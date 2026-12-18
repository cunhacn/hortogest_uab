/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Motor do POS de doca (FSS): venda e recebimento offline com numeração local por série, cadeia de integridade,
// verificação offline do PIN de supervisor, crédito e stock calculados sobre o pacote de referência + documentos locais.
// O servidor revalida e assina tudo na sincronização (ADR-R2-02); aqui evita-se emitir o que ele iria recusar.
import { allocateFifo, creditSaleViolations, type OpenItem } from "../../../domain-ts/src/fss/credit.ts";
import { closeCash, movementViolations, priceViolations } from "../../../domain-ts/src/fss/dock.ts";
import { verifyPin } from "../../../domain-ts/src/shared/crypto.ts";
import { chainHashSync, computeLine, documentTotals, formatDocumentNo, signableFields, type DocType, type LineResult, type Totals } from "../../../domain-ts/src/fss/invoicing.ts";
import type { SqlDb } from "../../../shared/core/db";
import type { SyncApi } from "../../../shared/core/api";
import type { LocalStore, SyncReport } from "../../../shared/core/store";
import type { RuleViolation } from "../../../shared/core/types";
import { uuidv7 } from "../../../shared/core/uuid";

// ------------------------------------------------------------------ pacote de referência (GET /api/v1/sync/reference, PosReference.cs)
export interface RefPrice { uid: string; unitPrice: number; minUnitPrice: number | null; validFrom: string; landingUid: string | null }
export interface RefProduct { id: number; code: string; name: string; uomCode: string; taxCode: string; taxPercent: number; exemptionCode: string | null; prices: RefPrice[] }
export interface RefLanding { uid: string; code: string; landedAt: string; vessel: string | null; fishingUid: string | null }
export interface RefStock { landingUid: string; productId: number; landed: number; remaining: number }
export interface RefBuyer {
  uid: string; code: string; fullName: string; nickname: string | null; taxId: string | null; idDocNo: string | null; phone: string | null; market: string | null;
  status: string; isActive: boolean; creditAuthorized: boolean; creditLimit: number; creditTermDays: number; openAmount: number; overdueAmount: number; blockedByOverdue: boolean;
}
export interface RefOpenItem { uid: string; buyerUid: string; documentNo: string; date: string; dueDate: string; open: number; daysOverdue: number }
export interface RefSeries { id: number; code: string; docType: DocType; contingency: boolean; nextNo: number; lastNo: number | null; lastHash: string }
export interface RefSupervisor { id: string; username: string; name: string; pinHash: string }
export interface RefPaymentMethod { code: string; name: string; requiresReference: boolean; isCash: boolean }
export interface Issuer { taxId: string; name: string; address: string; genericTaxId: string; software: string; validationNo: string }
export interface PosReference {
  issuer: Issuer; products: RefProduct[]; landings: RefLanding[]; stock: RefStock[]; buyers: RefBuyer[]; openItems: RefOpenItem[];
  paymentMethods: RefPaymentMethod[]; series: RefSeries[]; supervisors: RefSupervisor[]; parameters: Record<string, string>;
}

// ------------------------------------------------------------------ documentos emitidos neste POS (diário local)
export interface JournalLine { productId: number; code: string; name: string; uom: string; quantity: number; unitPrice: number; taxCode: string; taxPercent: number; exemptionCode: string | null; net: number; tax: number; approvedBy: string | null }
export interface JournalDoc {
  uid: string; kind: "SALE" | "RECEIPT"; docType: DocType; seriesId: number; number: number; documentNo: string; contingency: boolean;
  issuedAt: string; date: string; operator: string; cashSessionUid: string | null; landingUid: string | null; landingCode: string | null;
  buyerUid: string | null; customerTaxId: string; customerName: string; dueDate: string | null;
  lines: JournalLine[]; totals: { net: number; tax: number; gross: number }; payments: { method: string; name: string; amount: number; reference: string | null }[];
  allocations: { documentUid: string; documentNo: string; amount: number }[];
  chainHash: string; status: "PENDING" | "ACCEPTED" | "REJECTED"; serverSignature: string | null; serverHash: string | null; qr: string | null; printCount: number;
}

export interface SaleLineDraft { productId: number; quantity: number; unitPrice?: number; supervisor?: { username: string; pin: string } }
export interface SaleDraft { docType: "FR" | "FT"; landingUid: string | null; buyerUid?: string | null; customerTaxId?: string; customerName?: string; lines: SaleLineDraft[]; payments?: { method: string; amount: number; reference?: string }[] }
export interface PosContext { userId: string; userName: string; online: boolean; now?: Date }

export class PosError extends Error {
  constructor(readonly violations: RuleViolation[]) { super(violations.map((v) => `${v.ruleId}: ${v.message}`).join("\n")); }
}

const cents = (kz: number) => Math.round(kz * 100);
const kz = (c: number) => c / 100;
/** Data do documento no fuso de Luanda (UTC+1, sem hora de verão) — igual a DocumentService.LocalDate. */
export const localDate = (d: Date) => new Date(d.getTime() + 3_600_000).toISOString().slice(0, 10);
const addDays = (iso: string, n: number) => new Date(Date.parse(`${iso}T00:00:00Z`) + n * 86_400_000).toISOString().slice(0, 10);

export const POS_SCHEMA = `
CREATE TABLE IF NOT EXISTS pos_doc (uid TEXT PRIMARY KEY, issued_at TEXT NOT NULL, series_id INTEGER NOT NULL, number INTEGER NOT NULL, data TEXT NOT NULL);
CREATE INDEX IF NOT EXISTS ix_pos_doc_series ON pos_doc (series_id, number);   -- não único: um número recusado pelo servidor é reutilizado
`;

export class PosEngine {
  private ref: PosReference | null = null;
  constructor(private db: SqlDb, private store: LocalStore, readonly deviceId: string, private clock: () => Date = () => new Date()) {}

  async init() { await this.db.exec(POS_SCHEMA); await this.load(); }

  /** Lê o pacote de referência guardado (sem rede, usa o último recebido). */
  async load() {
    const keys = ["issuer", "products", "landings", "stock", "buyers", "openItems", "paymentMethods", "series", "supervisors", "parameters"] as const;
    const out: Record<string, unknown> = {};
    for (const k of keys) out[k] = await this.store.reference(k);
    this.ref = out.issuer ? (out as unknown as PosReference) : null;
    return this.ref;
  }
  get reference(): PosReference {
    if (!this.ref) throw new PosError([{ ruleId: "FSS-RN-003", message: "O POS ainda não recebeu os dados do servidor. Sincronize com rede." }]);
    return this.ref;
  }
  param(code: string, fallback: string) { return this.ref?.parameters?.[code] ?? fallback; }

  // ------------------------------------------------------------------ sincronização: envio, receção e pacote de referência
  /** Envia o pendente, recebe alterações e renova a referência; os contadores das séries passam a ser os do servidor quando já nada está pendente. */
  async sync(api: SyncApi): Promise<SyncReport> {
    const report = await this.store.sync(api);
    await this.reconcileJournal();
    if (report.offline || report.error) return report;
    try {
      const startedAt = this.clock().toISOString();
      await this.store.refreshReference(api);
      await this.store.setMeta("pos.refAt", startedAt);
      await this.load();
      const pending = await this.pendingUids();
      const docs = await this.journal();
      for (const s of this.reference.series) {
        const hasPending = docs.some((d) => d.seriesId === s.id && pending.has(d.uid));
        if (!hasPending) await this.store.setMeta(`pos.series.${s.id}`, JSON.stringify({ next: s.nextNo, lastHash: s.lastHash }));
      }
    } catch (e) {
      report.error = e instanceof Error ? e.message : String(e);
    }
    return report;
  }

  /** Atualiza o estado dos documentos do diário a partir das linhas confirmadas/recusadas pelo servidor. */
  private async reconcileJournal() {
    const pending = await this.pendingUids();
    const log = await this.store.syncLog();
    for (const d of await this.journal()) {
      if (d.status !== "PENDING" || pending.has(d.uid)) continue;
      const row = await this.store.get(d.kind === "SALE" ? "SALES_DOCUMENT" : "PAYMENT", d.uid);
      const rejected = log.some((l) => l.key === d.uid && l.status === "REJECTED");
      const upd: JournalDoc = { ...d, status: rejected ? "REJECTED" : "ACCEPTED" };
      if (row && typeof row.sdc_jws_signature === "string") { upd.serverSignature = row.sdc_jws_signature; upd.serverHash = String(row.sdc_chain_hash ?? ""); upd.qr = String(row.sdc_qr_payload ?? "") || null; }
      await this.saveJournal(upd);
    }
  }
  private async pendingUids() {
    const a = await this.store.pendingKeys("SALES_DOCUMENT");
    for (const k of await this.store.pendingKeys("PAYMENT")) a.add(k);
    return a;
  }

  // ------------------------------------------------------------------ séries e diário
  private async seriesState(s: RefSeries): Promise<{ next: number; lastHash: string }> {
    const m = await this.store.getMeta(`pos.series.${s.id}`);
    const local = m ? (JSON.parse(m) as { next: number; lastHash: string }) : null;
    return local && local.next >= s.nextNo ? local : { next: s.nextNo, lastHash: s.lastHash };
  }
  series(docType: DocType, contingency: boolean): RefSeries {
    const s = this.reference.series.find((x) => x.docType === docType && x.contingency === contingency);
    if (!s) throw new PosError([{ ruleId: "FSSR-004", message: `Sem série ${docType}${contingency ? " de contingência" : ""} ativa para este POS. Sincronize com rede.` }]);
    return s;
  }
  async journal(): Promise<JournalDoc[]> {
    return (await this.db.all<{ data: string }>("SELECT data FROM pos_doc ORDER BY issued_at DESC")).map((r) => JSON.parse(r.data) as JournalDoc);
  }
  async doc(uid: string) { return (await this.journal()).find((d) => d.uid === uid) ?? null; }
  private async saveJournal(d: JournalDoc) {
    await this.db.run("INSERT INTO pos_doc (uid, issued_at, series_id, number, data) VALUES (?, ?, ?, ?, ?) ON CONFLICT (uid) DO UPDATE SET data = excluded.data",
      [d.uid, d.issuedAt, d.seriesId, d.number, JSON.stringify(d)]);
  }
  async markPrinted(uid: string) {
    const d = await this.doc(uid);
    if (d) await this.saveJournal({ ...d, printCount: d.printCount + 1 });
    return d ? d.printCount + 1 : 0;
  }

  /** Documentos locais ainda não refletidos no pacote de referência (emitidos depois da última referência, ou por enviar). */
  private async localDeltas() {
    const refAt = (await this.store.getMeta("pos.refAt")) ?? "";
    const pending = await this.pendingUids();
    return (await this.journal()).filter((d) => d.status !== "REJECTED" && (d.issuedAt > refAt || pending.has(d.uid)));
  }

  // ------------------------------------------------------------------ vistas para o ecrã
  /** Preço em vigor: o do lote prevalece sobre o geral; o mais recente primeiro (igual a CurrentPriceAsync). */
  price(productId: number, landingUid: string | null, at = this.clock()): RefPrice | null {
    const p = this.reference.products.find((x) => x.id === productId);
    const valid = (p?.prices ?? []).filter((x) => Date.parse(x.validFrom) <= at.getTime() && (x.landingUid === null || x.landingUid === landingUid));
    valid.sort((a, b) => Number(b.landingUid !== null) - Number(a.landingUid !== null) || Date.parse(b.validFrom) - Date.parse(a.validFrom));
    return valid[0] ?? null;
  }

  async remaining(landingUid: string, productId: number): Promise<number> {
    const base = this.reference.stock.find((s) => s.landingUid === landingUid && s.productId === productId)?.remaining ?? 0;
    const sold = (await this.localDeltas()).filter((d) => d.kind === "SALE" && d.landingUid === landingUid)
      .reduce((a, d) => a + d.lines.filter((l) => l.productId === productId).reduce((x, l) => x + l.quantity, 0), 0);
    return base - sold;
  }

  /** Faturas em aberto do comprador: referência + FT emitidas localmente − recibos locais. */
  async openItems(buyerUid: string): Promise<(OpenItem & { documentNo: string })[]> {
    const items = this.reference.openItems.filter((o) => o.buyerUid === buyerUid)
      .map((o) => ({ documentUid: o.uid, documentNo: o.documentNo, documentDate: new Date(`${o.date}T00:00:00Z`), dueDate: new Date(`${o.dueDate}T00:00:00Z`), open: cents(o.open) }));
    const deltas = await this.localDeltas();
    for (const d of deltas.filter((x) => x.kind === "SALE" && x.docType === "FT" && x.buyerUid === buyerUid))
      if (!items.some((i) => i.documentUid === d.uid)) items.push({ documentUid: d.uid, documentNo: d.documentNo, documentDate: new Date(`${d.date}T00:00:00Z`), dueDate: new Date(`${d.dueDate ?? d.date}T00:00:00Z`), open: cents(d.totals.gross) });
    for (const r of deltas.filter((x) => x.kind === "RECEIPT"))
      for (const a of r.allocations) { const it = items.find((i) => i.documentUid === a.documentUid); if (it) it.open -= cents(a.amount); }
    return items.filter((i) => i.open > 0);
  }

  async buyerCredit(buyerUid: string) {
    const b = this.reference.buyers.find((x) => x.uid === buyerUid);
    if (!b) return null;
    const open = (await this.openItems(buyerUid)).reduce((a, i) => a + i.open, 0);
    const available = b.creditAuthorized && b.status === "ACTIVE" && !b.blockedByOverdue ? Math.max(0, cents(b.creditLimit) - open) : 0;
    return { buyer: b, open: kz(open), available: kz(available) };
  }

  async currentCash(): Promise<Record<string, unknown> | null> {
    return (await this.store.list("CASH_SESSION", (r) => r.css_dev_id === this.deviceId && r.css_status === "OPEN"))[0] ?? null;
  }

  // ------------------------------------------------------------------ caixa (FSS-RF-010, FSSR-011)
  async openCash(ctx: PosContext, openingFloat: number, landingUid: string | null) {
    if (await this.currentCash()) throw new PosError([{ ruleId: "FSS-RF-010", message: "Já existe uma caixa aberta neste POS." }]);
    if (openingFloat < 0) throw new PosError([{ ruleId: "FSS-RF-010", message: "O fundo de caixa não pode ser negativo." }]);
    return this.store.insert("CASH_SESSION", {
      css_dev_id: this.deviceId, css_operator_usr_id: ctx.userId, css_opened_at: (ctx.now ?? this.clock()).toISOString(), css_opening_float: openingFloat, css_lnd_uid: landingUid,
      css_status: "OPEN",
    });
  }

  async cashMovement(direction: "IN" | "OUT", amount: number, reason: string) {
    const css = await this.currentCash();
    if (!css) throw new PosError([{ ruleId: "FSS-RF-010", message: "Abra a caixa primeiro." }]);
    if (!(amount > 0) || !reason.trim()) throw new PosError([{ ruleId: "FSS-RF-010", message: "Indique o montante e o motivo." }]);
    return this.store.insert("CASH_MOVEMENT", { csm_css_uid: String(css.css_uid), csm_direction: direction, csm_amount: amount, csm_reason: reason.trim(), csm_occurred_at: this.clock().toISOString() });
  }

  /** Esperado em numerário = fundo + recebimentos em numerário da sessão + entradas − saídas. */
  async cashSummary() {
    const css = await this.currentCash();
    if (!css) return null;
    const uid = String(css.css_uid);
    const cashMethods = new Set(this.reference.paymentMethods.filter((m) => m.isCash).map((m) => m.code));
    const docs = (await this.journal()).filter((d) => d.cashSessionUid === uid && d.status !== "REJECTED");
    const byMethod = new Map<string, number>();
    for (const d of docs) for (const p of d.payments) byMethod.set(p.method, (byMethod.get(p.method) ?? 0) + cents(p.amount));
    const moves = await this.store.list("CASH_MOVEMENT", (r) => r.csm_css_uid === uid);
    const cashIn = [...byMethod].filter(([m]) => cashMethods.has(m)).map(([, v]) => v).concat(moves.filter((m) => m.csm_direction === "IN").map((m) => cents(Number(m.csm_amount))));
    const cashOut = moves.filter((m) => m.csm_direction === "OUT").map((m) => cents(Number(m.csm_amount)));
    const tolerance = cents(Number(this.param("FSS_CASH_DIFF_TOLERANCE", "500")));
    const expected = closeCash(cents(Number(css.css_opening_float)), cashIn, cashOut, 0, tolerance).expected;
    return { session: css, documents: docs, byMethod: [...byMethod].map(([m, v]) => ({ method: m, amount: kz(v) })), movements: moves, expected: kz(expected), tolerance: kz(tolerance), cashIn, cashOut };
  }

  async closeCashSession(counted: number, remarks: string) {
    const sum = await this.cashSummary();
    if (!sum) throw new PosError([{ ruleId: "FSS-RF-010", message: "Não há caixa aberta." }]);
    const c = closeCash(cents(Number(sum.session.css_opening_float)), sum.cashIn, sum.cashOut, cents(counted), cents(sum.tolerance));
    if (c.requiresJustification && remarks.trim().length < 5)
      throw new PosError([{ ruleId: "FSSR-011", message: `Diferença de ${kz(c.difference).toFixed(2)} Kz acima da tolerância: justifique.` }]);
    await this.store.update("CASH_SESSION", String(sum.session.css_uid), {
      // o esperado e a diferença são recalculados pelo servidor (PosCashValidator); o POS só envia a contagem
      css_status: "CLOSED", css_closed_at: this.clock().toISOString(), css_counted_cash: counted, css_remarks: remarks.trim() || null,
    });
    return { expected: kz(c.expected), difference: kz(c.difference) };
  }

  // ------------------------------------------------------------------ venda (FSS-RF-003, FSSR-001..007, 012)
  /** Calcula e valida a venda sem a emitir (pré-visualização no ecrã). */
  async preview(draft: SaleDraft, ctx: PosContext) {
    const ref = this.reference;
    const v: RuleViolation[] = [];
    const now = ctx.now ?? this.clock();
    const lines: JournalLine[] = [];
    const results: LineResult[] = [];
    for (const l of draft.lines) {
      const p = ref.products.find((x) => x.id === l.productId);
      if (!p) { v.push({ ruleId: "FSS-RF-009", message: `Produto ${l.productId} inexistente.` }); continue; }
      const price = this.price(p.id, draft.landingUid, now);
      if (!price && l.unitPrice === undefined) { v.push({ ruleId: "FSS-RF-009", message: `${p.name}: sem preço em vigor.` }); continue; }
      if (!(l.quantity > 0)) { v.push({ ruleId: "FSS-RF-003", message: `${p.name}: quantidade inválida.` }); continue; }
      const unit = cents(l.unitPrice ?? price!.unitPrice);
      let approvedBy: string | null = null;
      const min = price?.minUnitPrice ?? null;
      if (min !== null && unit < cents(min)) {
        approvedBy = this.approve(l.supervisor, ctx);
        v.push(...priceViolations(unit, cents(min), approvedBy !== null));
      }
      if (draft.landingUid) {
        const rem = await this.remaining(draft.landingUid, p.id);
        const landed = ref.stock.find((s) => s.landingUid === draft.landingUid && s.productId === p.id)?.landed ?? 0;
        const alreadyInDraft = lines.filter((x) => x.productId === p.id).reduce((a, x) => a + x.quantity, 0);
        v.push(...movementViolations(landed, landed - rem + alreadyInDraft, l.quantity).map((x) => ({ ...x, message: `${p.name}: só restam ${rem - alreadyInDraft} caixa(s) no lote.` })));
      }
      const r = computeLine({ quantity: l.quantity, unitPriceBase: unit, discount: 0, taxPercent: p.taxPercent, taxCode: p.taxCode as "NOR", exemptionCode: p.exemptionCode ?? undefined });
      results.push(r);
      lines.push({ productId: p.id, code: p.code, name: p.name, uom: p.uomCode, quantity: l.quantity, unitPrice: kz(unit), taxCode: p.taxCode, taxPercent: p.taxPercent, exemptionCode: p.exemptionCode, net: kz(r.netAmount), tax: kz(r.taxAmount), approvedBy });
    }
    if (lines.length === 0 && v.length === 0) v.push({ ruleId: "FSS-RF-003", message: "Adicione pelo menos um produto." });
    const totals = documentTotals(results);
    const buyer = draft.buyerUid ? ref.buyers.find((b) => b.uid === draft.buyerUid) ?? null : null;
    let dueDate: string | null = null;
    if (draft.docType === "FT") {
      if (!buyer) v.push({ ruleId: "FSSR-001", message: "Vendas a crédito exigem um comprador registado." });
      else {
        const items = await this.openItems(buyer.uid);
        const blockDays = Number(this.param("FSS_CREDIT_BLOCK_OVERDUE_DAYS", "15"));
        const credit = creditSaleViolations({ uid: buyer.uid, creditAuthorized: buyer.creditAuthorized, creditLimit: cents(buyer.creditLimit), status: buyer.status === "ACTIVE" && !buyer.blockedByOverdue ? "ACTIVE" : "BLOCKED", taxId: buyer.taxId ?? undefined, idDocumentNo: buyer.idDocNo ?? undefined },
          items, totals.grossTotal, new Date(`${localDate(now)}T00:00:00Z`), blockDays);
        // offline (contingência) a venda é registada e o servidor avisa o Financeiro; com rede, recusa-se já (o servidor recusaria)
        if (ctx.online) v.push(...credit);
        dueDate = addDays(localDate(now), buyer.creditTermDays);
      }
    }
    const payments = draft.docType === "FR" ? this.payments(draft, totals, v) : [];
    return { lines, totals, buyer, dueDate, payments, violations: v };
  }

  /** FSSR-006 offline: o supervisor (Direção/Financeiro, lista já filtrada no servidor) confirma com o PIN, verificado contra o hash PBKDF2 do pacote. */
  private approve(sup: SaleLineDraft["supervisor"], _ctx: PosContext): string | null {
    if (!sup) return null;
    const s = this.reference.supervisors.find((x) => x.username.toLowerCase() === sup.username.trim().toLowerCase());
    return s && verifyPin(sup.pin, s.pinHash) ? s.id : null;
  }

  private payments(draft: SaleDraft, totals: Totals, v: RuleViolation[]) {
    const methods = this.reference.paymentMethods;
    const list = draft.payments?.length ? draft.payments : [{ method: "NU", amount: kz(totals.grossTotal) }];
    const out = list.map((p) => {
      const m = methods.find((x) => x.code === p.method);
      if (!m) v.push({ ruleId: "FSS-RF-004", message: `Meio de pagamento ${p.method} inválido.` });
      else if (m.requiresReference && !p.reference?.trim()) v.push({ ruleId: "FSS-RF-004", message: `Indique a referência (${m.name}).` });
      return { method: p.method, name: m?.name ?? p.method, amount: p.amount, reference: p.reference?.trim() || null };
    });
    if (out.reduce((a, p) => a + cents(p.amount), 0) !== totals.grossTotal) v.push({ ruleId: "FSS-RF-004", message: "Os pagamentos têm de somar o total do documento." });
    return out;
  }

  /** Emite a venda: número seguinte da série (normal com rede, contingência sem rede), cadeia de hash e mutação para o servidor. */
  async sell(draft: SaleDraft, ctx: PosContext): Promise<JournalDoc> {
    const pv = await this.preview(draft, ctx);
    if (pv.violations.length) throw new PosError(pv.violations);
    const css = await this.currentCash();
    const cashUsed = pv.payments.some((p) => this.reference.paymentMethods.find((m) => m.code === p.method)?.isCash);
    if (cashUsed && !css) throw new PosError([{ ruleId: "FSS-RF-010", message: "Abra a caixa antes de vender a dinheiro." }]);
    const now = ctx.now ?? this.clock();
    const issuer = this.reference.issuer;
    const customerTaxId = pv.buyer?.taxId || draft.customerTaxId?.trim() || issuer.genericTaxId;
    const customerName = pv.buyer?.fullName ?? (draft.customerName?.trim() || "Consumidor final");
    const landing = draft.landingUid ? this.reference.landings.find((l) => l.uid === draft.landingUid) ?? null : null;
    const doc = await this.number(draft.docType, !ctx.online, now, customerTaxId, customerName, pv.totals, async (uid, s, number, documentNo, hash) => {
      await this.store.insert("SALES_DOCUMENT", {
        docType: draft.docType, seriesId: s.id, number, contingency: s.contingency, buyerUid: pv.buyer?.uid ?? null,
        customerTaxId: pv.buyer ? null : draft.customerTaxId?.trim() || null, customerName: pv.buyer ? null : draft.customerName?.trim() || null,
        landingUid: draft.landingUid, cashSessionUid: css ? String(css.css_uid) : null, clientChainHash: hash, issuedAt: now.toISOString(),
        lines: pv.lines.map((l) => ({ productId: l.productId, quantity: l.quantity, unitPrice: l.unitPrice, discount: 0, priceApprovedBy: l.approvedBy })),
        payments: draft.docType === "FR" ? pv.payments.map((p) => ({ method: p.method, amount: p.amount, reference: p.reference })) : null,
        // campos só locais (ignorados pelo servidor), para listar antes da confirmação
        sdc_document_no: documentNo, sdc_gross_total: kz(pv.totals.grossTotal),
      }, uid);
      return {
        kind: "SALE", landingUid: draft.landingUid, landingCode: landing?.code ?? null, buyerUid: pv.buyer?.uid ?? null, dueDate: pv.dueDate,
        lines: pv.lines, payments: pv.payments, allocations: [], cashSessionUid: css ? String(css.css_uid) : null, operator: ctx.userName,
      };
    });
    return doc;
  }

  // ------------------------------------------------------------------ recebimento de dívida (FSS-RF-006, FSSR-009)
  async receive(buyerUid: string, amount: number, method: string, reference: string | null, ctx: PosContext): Promise<JournalDoc> {
    const b = this.reference.buyers.find((x) => x.uid === buyerUid);
    if (!b) throw new PosError([{ ruleId: "FSS-RF-006", message: "Comprador inexistente." }]);
    const m = this.reference.paymentMethods.find((x) => x.code === method);
    if (!m) throw new PosError([{ ruleId: "FSS-RF-006", message: `Meio de pagamento ${method} inválido.` }]);
    if (m.requiresReference && !reference?.trim()) throw new PosError([{ ruleId: "FSS-RF-004", message: `Indique a referência (${m.name}).` }]);
    if (!(amount > 0)) throw new PosError([{ ruleId: "FSSR-009", message: "O valor recebido tem de ser positivo." }]);
    const css = await this.currentCash();
    if (m.isCash && !css) throw new PosError([{ ruleId: "FSS-RF-010", message: "Abra a caixa antes de receber a dinheiro." }]);
    const items = await this.openItems(buyerUid);
    const { allocations, unallocated } = allocateFifo(cents(amount), items);
    if (unallocated > 0) throw new PosError([{ ruleId: "FSSR-009", message: `O valor excede a dívida em ${kz(unallocated).toFixed(2)} Kz.` }]);
    const now = ctx.now ?? this.clock();
    const totals = { netTotal: cents(amount), taxPayable: 0, grossTotal: cents(amount) };
    const customerTaxId = b.taxId || this.reference.issuer.genericTaxId;
    const allocs = allocations.map((a) => ({ documentUid: a.documentUid, documentNo: items.find((i) => i.documentUid === a.documentUid)!.documentNo, amount: kz(a.amount) }));
    return this.number("RC", !ctx.online, now, customerTaxId, b.fullName, totals, async (uid, s, number, documentNo, hash) => {
      await this.store.insert("PAYMENT", {
        buyerUid, amount, method, reference: reference?.trim() || null, allocations: allocs.map((a) => ({ documentUid: a.documentUid, amount: a.amount })),
        cashSessionUid: css ? String(css.css_uid) : null, seriesId: s.id, number, issuedAt: now.toISOString(), clientChainHash: hash, contingency: s.contingency,
        sdc_document_no: documentNo,
      }, uid);
      return {
        kind: "RECEIPT", landingUid: null, landingCode: null, buyerUid, dueDate: null, lines: [], payments: [{ method, name: m.name, amount, reference: reference?.trim() || null }],
        allocations: allocs, cashSessionUid: css ? String(css.css_uid) : null, operator: ctx.userName,
      };
    });
  }

  /** Atribui o número (FSSR-004), calcula a cadeia (FSSR-005) e grava, tudo numa transação: sem falhas nem números repetidos. */
  private async number(docType: DocType, contingency: boolean, now: Date, customerTaxId: string, customerName: string, totals: Totals,
    write: (uid: string, s: RefSeries, number: number, documentNo: string, hash: string) => Promise<Pick<JournalDoc, "kind" | "landingUid" | "landingCode" | "buyerUid" | "dueDate" | "lines" | "payments" | "allocations" | "cashSessionUid" | "operator">>): Promise<JournalDoc> {
    const s = this.series(docType, contingency);
    let doc: JournalDoc | null = null;
    await this.db.tx(async () => {
      const st = await this.seriesState(s);
      if (s.lastNo !== null && st.next > s.lastNo) throw new PosError([{ ruleId: "FSSR-004", message: `Série ${s.code} esgotada: sincronize para receber um novo bloco.` }]);
      const number = st.next;
      const documentNo = formatDocumentNo(docType, s.code, number);
      const date = localDate(now);
      const signable = signableFields({ documentNo, taxId: this.reference.issuer.taxId, type: docType, date, customerTaxId, customerCountry: "AO", customerName, totals }, this.reference.issuer.genericTaxId);
      const hash = chainHashSync(st.lastHash, signable);
      const uid = uuidv7(now.getTime());
      const rest = await write(uid, s, number, documentNo, hash);
      doc = {
        ...rest, uid, docType, seriesId: s.id, number, documentNo, contingency: s.contingency, issuedAt: now.toISOString(), date,
        customerTaxId: signable.customerTaxID, customerName, totals: { net: kz(totals.netTotal), tax: kz(totals.taxPayable), gross: kz(totals.grossTotal) },
        chainHash: hash, status: "PENDING", serverSignature: null, serverHash: null, qr: null, printCount: 0,
      };
      await this.saveJournal(doc);
      await this.store.setMeta(`pos.series.${s.id}`, JSON.stringify({ next: number + 1, lastHash: hash }));
    });
    return doc!;
  }
}

/** Código de 4 caracteres impresso no documento (1.º, 11.º, 21.º e 31.º da assinatura JWS; em contingência, do hash) — igual a DocumentSigning.ShortSignature. */
export function shortSignature(sigOrHash: string) {
  const tail = sigOrHash.includes(".") ? sigOrHash.slice(sigOrHash.lastIndexOf(".") + 1) : sigOrHash;
  return [0, 10, 20, 30].filter((i) => i < tail.length).map((i) => tail[i]).join("");
}

/** Assinatura a imprimir: a do servidor quando já confirmada; senão o hash da cadeia local (contingência). */
export const printedSignature = (d: JournalDoc) => (d.serverSignature && !d.contingency ? d.serverSignature : d.serverHash || d.chainHash);

/** Conteúdo do QR (igual a DocumentSigning.QrPayload); o do servidor prevalece quando o documento já foi confirmado. */
export function qrPayload(d: JournalDoc, issuer: Issuer) {
  if (d.qr) return d.qr;
  const money = (v: number) => (v < 0 ? "-" : "") + Math.abs(v).toFixed(2);
  return [`A:${issuer.taxId}`, `B:${d.customerTaxId}`, `C:${d.docType}`, `D:${d.documentNo}`, `E:${d.date}`, `F:${money(d.totals.gross)}`, `G:${money(d.totals.tax)}`,
    `H:${shortSignature(printedSignature(d))}`, `I:${d.contingency ? "C" : "N"}`].join("*");
}
