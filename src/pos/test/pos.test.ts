/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, expect, it } from "vitest";
import { chainHashSync, signableFields } from "../../domain-ts/src/fss/invoicing.ts";
import type { Mutation, MutationResult, PullResponse, SyncApi } from "../../shared/core/api";
import { LocalStore } from "../../shared/core/store";
import { encodeCp860, receiptBytes, receiptModel, receiptText, COLS } from "../src/core/escpos";
import { MemoryPrinter, SunmiPrinter } from "../src/core/printer";
import { PosEngine, PosError, qrPayload, shortSignature, type PosReference } from "../src/core/pos";
import { memDb } from "./memdb";

const DEV = "01926000-0000-7000-8000-00000000d002";
const LOT = "01926000-0000-7000-8000-0000000a0001";
const MAMAZE = "01926000-0000-7000-8000-00000000b001";
const JOANA = "01926000-0000-7000-8000-00000000b004";
const DIRECAO = "01926000-0000-7000-8000-0000000000d1";
// hash gerado com o mesmo algoritmo do servidor (PosPin.cs) para o PIN 1357 — ver domain-ts/test/crypto.test.ts
const PIN_1357 = "pbkdf2-sha256$20000$AAECAwQFBgcICQoLDA0ODw==$e+80Ql8FSFADEmkDKxBpl+0Hy1W1ma9GKqGakTdYgJo=";
const SELLER = { userId: "01926000-0000-7000-8000-0000000000a5", userName: "Teresa Domingos" };

function reference(over: Partial<PosReference> = {}): PosReference {
  return {
    issuer: { taxId: "5417000001", name: "Hortomar — Pescas e Comércio, Lda.", address: "Ilha de Luanda, Luanda", genericTaxId: "999999999", software: "HortoGest 1.0.0", validationNo: "" },
    products: [
      { id: 1, code: "CRP-CX", name: "Carapau fresco — caixa", uomCode: "BX", taxCode: "NOR", taxPercent: 14, exemptionCode: null, prices: [{ uid: "p1", unitPrice: 35000, minUnitPrice: 30000, validFrom: "2026-01-01T00:00:00Z", landingUid: null }] },
      { id: 2, code: "SRD-CX", name: "Sardinha fresca — caixa", uomCode: "BX", taxCode: "NOR", taxPercent: 14, exemptionCode: null, prices: [{ uid: "p2", unitPrice: 18000, minUnitPrice: 15000, validFrom: "2026-01-01T00:00:00Z", landingUid: null }, { uid: "p2l", unitPrice: 17000, minUnitPrice: 15000, validFrom: "2026-10-01T00:00:00Z", landingUid: LOT }] },
    ],
    landings: [{ uid: LOT, code: "D-2026-0001", landedAt: "2026-10-15T19:00:00Z", vessel: "Hortomar I", fishingUid: null }],
    stock: [{ landingUid: LOT, productId: 1, landed: 20, remaining: 10 }, { landingUid: LOT, productId: 2, landed: 50, remaining: 50 }],
    buyers: [
      { uid: MAMAZE, code: "C0001", fullName: "Maria José Kiala", nickname: "Mamã Zé", taxId: "000123456LA041", idDocNo: null, phone: null, market: "Kikolo", status: "ACTIVE", isActive: true, creditAuthorized: true, creditLimit: 500000, creditTermDays: 7, openAmount: 300000, overdueAmount: 0, blockedByOverdue: false },
      { uid: JOANA, code: "C0004", fullName: "Joana Manuel", nickname: null, taxId: null, idDocNo: null, phone: null, market: null, status: "ACTIVE", isActive: true, creditAuthorized: false, creditLimit: 0, creditTermDays: 7, openAmount: 0, overdueAmount: 0, blockedByOverdue: false },
    ],
    openItems: [
      { uid: "ft-old", buyerUid: MAMAZE, documentNo: "FT HGSEDEFT2026/1", date: "2026-10-10", dueDate: "2026-10-17", open: 200000, daysOverdue: 0 },
      { uid: "ft-new", buyerUid: MAMAZE, documentNo: "FT HGSEDEFT2026/2", date: "2026-10-14", dueDate: "2026-10-21", open: 100000, daysOverdue: 0 },
    ],
    paymentMethods: [{ code: "NU", name: "Numerário", requiresReference: false, isCash: true }, { code: "CD", name: "Cartão de débito", requiresReference: true, isCash: false }],
    series: [
      { id: 11, code: "HGP0002FR2026", docType: "FR", contingency: false, nextNo: 1, lastNo: 500, lastHash: "" },
      { id: 12, code: "HGP0002FT2026", docType: "FT", contingency: false, nextNo: 1, lastNo: 500, lastHash: "" },
      { id: 13, code: "HGP0002RC2026", docType: "RC", contingency: false, nextNo: 1, lastNo: 500, lastHash: "" },
      { id: 21, code: "HGP0002CFR2026", docType: "FR", contingency: true, nextNo: 4, lastNo: 500, lastHash: "abc" },
      { id: 22, code: "HGP0002CFT2026", docType: "FT", contingency: true, nextNo: 1, lastNo: 500, lastHash: "" },
      { id: 23, code: "HGP0002CRC2026", docType: "RC", contingency: true, nextNo: 1, lastNo: 500, lastHash: "" },
    ],
    supervisors: [{ id: DIRECAO, username: "direcao", name: "Ana Mendes (Direção)", pinHash: PIN_1357 }],
    parameters: { FSS_CASH_DIFF_TOLERANCE: "500", FSS_CREDIT_BLOCK_OVERDUE_DAYS: "15" },
    ...over,
  };
}

/** Servidor falso: aceita (ou recusa) as mutações e devolve a referência configurada. */
class FakeApi implements SyncApi {
  pushed: Mutation[] = [];
  reject = new Set<string>();
  constructor(public ref: PosReference) {}
  async push(ms: Mutation[]): Promise<MutationResult[]> {
    this.pushed.push(...ms);
    return ms.map((m) => this.reject.has(m.key)
      ? { mutationUid: m.mutationUid, status: "REJECTED", serverVersion: null, row: null, ruleViolations: [{ ruleId: "FSSR-002", message: "Limite de crédito excedido." }], conflicts: [] }
      : { mutationUid: m.mutationUid, status: "APPLIED", serverVersion: 1, conflicts: [], ruleViolations: [],
        row: m.table === "SALES_DOCUMENT" || m.table === "PAYMENT" ? { sdc_uid: m.key, sdc_chain_hash: m.changed.clientChainHash, sdc_jws_signature: "eyJhbGciOiJSUzI1NiJ9.eyJ9.SIGNATURE_FROM_SERVER_0123456789abcdefghij", sdc_qr_payload: null } : { ...m.changed, [`${m.table === "CASH_SESSION" ? "css" : "csm"}_uid`]: m.key } });
  }
  async pull(since: number): Promise<PullResponse> { return { changes: [], nextSince: since, hasMore: false }; }
  async reference() { return this.ref as unknown as Record<string, unknown>; }
}

async function setup(ref = reference(), now = new Date("2026-10-21T09:30:00Z")) {
  const db = await memDb();
  const store = new LocalStore(db, () => now);
  const api = new FakeApi(ref);
  await store.refreshReference(api);
  const pos = new PosEngine(db, store, DEV, () => now);
  await pos.init();
  return { db, store, api, pos, now };
}
const offline = { ...SELLER, online: false };
const online = { ...SELLER, online: true };

describe("POS — venda offline em contingência (FSS-RN-003, FSSR-004/005)", () => {
  it("numera na série de contingência, encadeia o hash e enfileira o documento completo", async () => {
    const { pos, store } = await setup();
    await pos.openCash(offline, 20000, LOT);
    const d1 = await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 2 }] }, offline);
    const d2 = await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 1 }] }, offline);
    expect([d1.documentNo, d2.documentNo]).toEqual(["FR HGP0002CFR2026/4", "FR HGP0002CFR2026/5"]);
    expect(d1.totals).toEqual({ net: 70000, tax: 9800, gross: 79800 });
    expect(d1.customerName).toBe("Consumidor final");
    expect(d1.customerTaxId).toBe("999999999");
    const s1 = signableFields({ documentNo: d1.documentNo, taxId: "5417000001", type: "FR", date: "2026-10-21", customerName: "Consumidor final", totals: { netTotal: 7_000_000, taxPayable: 980_000, grossTotal: 7_980_000 } });
    expect(d1.chainHash).toBe(chainHashSync("abc", s1));                         // continua a cadeia recebida do servidor
    expect(d2.chainHash).toBe(chainHashSync(d1.chainHash, signableFields({ documentNo: d2.documentNo, taxId: "5417000001", type: "FR", date: "2026-10-21", customerName: "Consumidor final", totals: { netTotal: 3_500_000, taxPayable: 490_000, grossTotal: 3_990_000 } })));
    expect(await store.pendingKeys("SALES_DOCUMENT")).toEqual(new Set([d1.uid, d2.uid]));
    expect(await pos.remaining(LOT, 1)).toBe(7);
  });

  it("não vende mais do que resta no lote (FSSR-007) nem sem caixa aberta (FSS-RF-010)", async () => {
    const { pos } = await setup();
    await expect(pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 1 }] }, offline)).rejects.toThrow(/FSS-RF-010/);
    await pos.openCash(offline, 0, LOT);
    await expect(pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 6 }, { productId: 1, quantity: 5 }] }, offline)).rejects.toThrow(/FSSR-007/);
  });

  it("usa o preço do lote quando existe", async () => {
    const { pos } = await setup();
    expect(pos.price(2, LOT)!.unitPrice).toBe(17000);
    expect(pos.price(2, null)!.unitPrice).toBe(18000);
  });
});

describe("POS — preço abaixo do mínimo com PIN de supervisor verificado offline (FSSR-006)", () => {
  it("recusa sem supervisor ou com PIN errado e aceita com o PIN certo", async () => {
    const { pos, store } = await setup();
    await pos.openCash(offline, 0, LOT);
    const line = { productId: 1, quantity: 1, unitPrice: 29000 };
    await expect(pos.sell({ docType: "FR", landingUid: LOT, lines: [line] }, offline)).rejects.toThrow(/FSSR-006/);
    await expect(pos.sell({ docType: "FR", landingUid: LOT, lines: [{ ...line, supervisor: { username: "direcao", pin: "0000" } }] }, offline)).rejects.toThrow(/FSSR-006/);
    const d = await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ ...line, supervisor: { username: "DIRECAO", pin: "1357" } }] }, offline);
    expect(d.lines[0].approvedBy).toBe(DIRECAO);
    const row = await store.get("SALES_DOCUMENT", d.uid);
    expect((row!.lines as { priceApprovedBy: string }[])[0].priceApprovedBy).toBe(DIRECAO);
  });
});

describe("POS — crédito (FSSR-001/002) e recebimentos FIFO (FSSR-009)", () => {
  it("com rede recusa o que o servidor recusaria; sem rede regista em contingência", async () => {
    const { pos } = await setup();
    await expect(pos.sell({ docType: "FT", landingUid: LOT, buyerUid: JOANA, lines: [{ productId: 2, quantity: 1 }] }, online)).rejects.toThrow(/FSSR-001/);
    await expect(pos.sell({ docType: "FT", landingUid: LOT, buyerUid: MAMAZE, lines: [{ productId: 1, quantity: 6 }] }, online)).rejects.toThrow(/FSSR-002/);   // 239 400 > 200 000 disponível
    const ok = await pos.sell({ docType: "FT", landingUid: LOT, buyerUid: MAMAZE, lines: [{ productId: 2, quantity: 5 }] }, online);
    expect(ok.dueDate).toBe("2026-10-28");
    expect(ok.contingency).toBe(false);
    expect((await pos.buyerCredit(MAMAZE))!.available).toBe(200000 - 96900);
    const cont = await pos.sell({ docType: "FT", landingUid: LOT, buyerUid: MAMAZE, lines: [{ productId: 1, quantity: 6 }] }, offline);
    expect(cont.contingency).toBe(true);
  });

  it("imputa o recebimento às faturas mais antigas e não aceita mais do que a dívida", async () => {
    const { pos } = await setup();
    await pos.openCash(offline, 0, LOT);
    await expect(pos.receive(MAMAZE, 300000.01, "NU", null, offline)).rejects.toThrow(/FSSR-009/);
    await expect(pos.receive(MAMAZE, 1000, "CD", null, offline)).rejects.toThrow(/FSS-RF-004/);
    const rc = await pos.receive(MAMAZE, 250000, "NU", null, offline);
    expect(rc.documentNo).toBe("RC HGP0002CRC2026/1");
    expect(rc.allocations).toEqual([{ documentUid: "ft-old", documentNo: "FT HGSEDEFT2026/1", amount: 200000 }, { documentUid: "ft-new", documentNo: "FT HGSEDEFT2026/2", amount: 50000 }]);
    expect((await pos.openItems(MAMAZE)).map((i) => i.open)).toEqual([5_000_000]);
    expect(rc.totals).toEqual({ net: 250000, tax: 0, gross: 250000 });
  });
});

describe("POS — caixa (FSS-RF-010, FSSR-011)", () => {
  it("esperado = fundo + numerário − saídas; diferença acima da tolerância exige justificação", async () => {
    const { pos, store } = await setup();
    await pos.openCash(offline, 20000, LOT);
    await expect(pos.openCash(offline, 0, LOT)).rejects.toThrow(/Já existe uma caixa aberta/);
    await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 1 }] }, offline);                                   // 39 900 NU
    await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 2, quantity: 1 }], payments: [{ method: "CD", amount: 19380, reference: "TPA-1" }] }, offline);   // TPA não conta
    await pos.cashMovement("OUT", 5000, "Gelo");
    const sum = await pos.cashSummary();
    expect(sum!.expected).toBe(54900);
    await expect(pos.closeCashSession(52000, "")).rejects.toThrow(/FSSR-011/);
    expect(await pos.closeCashSession(54600, "")).toEqual({ expected: 54900, difference: -300 });
    const css = await store.list("CASH_SESSION");
    expect(css[0].css_status).toBe("CLOSED");
    expect(css[0].css_expected_cash).toBeUndefined();                       // o servidor recalcula (não é campo editável no POS)
  });
});

describe("POS — sincronização", () => {
  it("após aceitação guarda a assinatura do servidor e passa a usar os contadores do servidor", async () => {
    const { pos, api } = await setup();
    await pos.openCash(offline, 0, LOT);
    const d = await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 1 }] }, online);
    expect(d.documentNo).toBe("FR HGP0002FR2026/1");
    api.ref = reference({ series: reference().series.map((s) => (s.id === 11 ? { ...s, nextNo: 2, lastHash: d.chainHash } : s)), stock: [{ landingUid: LOT, productId: 1, landed: 20, remaining: 9 }] });
    const r = await pos.sync(api);
    expect(r.rejected).toBe(0);
    const j = (await pos.doc(d.uid))!;
    expect(j.status).toBe("ACCEPTED");
    expect(j.serverSignature).toContain("SIGNATURE_FROM_SERVER");
    expect(await pos.remaining(LOT, 1)).toBe(9);                             // não conta duas vezes depois da nova referência
    const d2 = await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 1 }] }, online);
    expect(d2.number).toBe(2);
  });

  it("um documento recusado não deixa falha na numeração", async () => {
    const { pos, api } = await setup();
    const d = await pos.sell({ docType: "FT", landingUid: LOT, buyerUid: MAMAZE, lines: [{ productId: 2, quantity: 1 }] }, online);
    api.reject.add(d.uid);
    await pos.sync(api);
    expect((await pos.doc(d.uid))!.status).toBe("REJECTED");
    const again = await pos.sell({ docType: "FT", landingUid: LOT, buyerUid: MAMAZE, lines: [{ productId: 2, quantity: 1 }] }, online);
    expect(again.number).toBe(1);                                            // o servidor continua em 1
  });

  it("sem dados de referência o POS não vende", async () => {
    const db = await memDb();
    const store = new LocalStore(db);
    const pos = new PosEngine(db, store, DEV);
    await pos.init();
    await expect(pos.sell({ docType: "FR", landingUid: null, lines: [{ productId: 1, quantity: 1 }] }, offline)).rejects.toBeInstanceOf(PosError);
  });
});

describe("Talão ESC/POS 58 mm", () => {
  it("contém os elementos obrigatórios, cabe em 32 colunas e gera os comandos ESC/POS", async () => {
    const { pos } = await setup();
    await pos.openCash(offline, 0, LOT);
    const d = await pos.sell({ docType: "FR", landingUid: LOT, lines: [{ productId: 1, quantity: 2 }] }, offline);
    const model = receiptModel(d, pos.reference.issuer, "Original");
    const text = receiptText(model);
    for (const s of ["FATURA-RECIBO", d.documentNo, "Consumidor final", "TOTAL Kz", "79.800,00", "Lote D-2026-0001", "contingencia", "NIF 5417000001"]) expect(text).toContain(s);
    expect(text.split("\n").every((l) => l.length <= COLS)).toBe(true);
    const bytes = receiptBytes(model);
    expect(Array.from(bytes.slice(0, 5))).toEqual([0x1b, 0x40, 0x1b, 0x74, 3]);
    const hex = Buffer.from(bytes).toString("hex");
    expect(hex).toContain("1d286b0300315130");                              // imprimir QR
    expect(hex).toContain(Buffer.from(qrPayload(d, pos.reference.issuer)).toString("hex"));
    expect(qrPayload(d, pos.reference.issuer)).toBe(`A:5417000001*B:999999999*C:FR*D:${d.documentNo}*E:2026-10-21*F:79800.00*G:9800.00*H:${shortSignature(d.chainHash)}*I:C`);
    const printer = new MemoryPrinter();
    await printer.printRaw(bytes);
    expect(printer.jobs).toHaveLength(1);
  });

  it("CP860: acentos portugueses e substituição do resto", () => {
    expect(encodeCp860("ção")).toEqual([0x87, 0x84, 0x6f]);
    expect(encodeCp860("Mãe — n.º")).toEqual([0x4d, 0x84, 0x65, 0x20, 0x2d, 0x20, 0x6e, 0x2e, 0xa7]);
    expect(encodeCp860("😀")).toEqual([0x3f]);
  });

  it("Sunmi: envia base64 ao módulo nativo; sem módulo fica indisponível", async () => {
    const sent: string[] = [];
    const p = new SunmiPrinter({ sendRAWData: (b) => { sent.push(b); } });
    await p.printRaw(new Uint8Array([0x1b, 0x40]));
    expect(sent).toEqual(["G0A="]);
    expect(await new SunmiPrinter(null).available()).toBe(false);
  });
});

import { parseQty } from "../src/screens/format";
describe("quantidade escrita no POS", () => {
  it("aceita caixas inteiras; vazio = 0", () => {
    expect(parseQty("12")).toBe(12);
    expect(parseQty("007")).toBe(7);
    expect(parseQty("")).toBe(0);
  });
  it("recusa meia caixa, negativos e texto inválido", () => {
    expect(parseQty("2,5")).toBeNull();
    expect(parseQty("2.5")).toBeNull();
    expect(parseQty("-1")).toBeNull();
    expect(parseQty("abc")).toBeNull();
  });
});
