/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/**
 * Faturação certificável AGT (Decreto Presidencial n.º 71/25; especificação "Faturação Eletrónica", schema 2.0).
 * Cálculo de linhas e totais, formato do documentNo, numeração sem falhas por série,
 * cadeia de integridade local e preparação dos campos assinados (JWS RS256 — assinatura feita no servidor/HSM).
 */
import { type Cents, DomainError, roundHalfUp, type RuleViolation } from '../shared/common.ts';
import { sha256Hex } from '../shared/crypto.ts';

export type DocType = 'FT' | 'FR' | 'NC' | 'ND' | 'RC' | 'RG' | 'AR' | 'FA';

export interface LineInput {
  quantity: number; // até 3 casas decimais
  unitPriceBase: Cents; // preço antes de descontos e impostos
  discount: Cents; // desconto total da linha
  taxPercent: number; // ex.: 14
  exemptionCode?: string;
  taxCode: 'NOR' | 'INT' | 'RED' | 'ISE' | 'OUT';
}

export interface LineResult {
  unitPrice: Cents;
  netAmount: Cents;
  taxAmount: Cents;
}

// Os mesmos cálculos do servidor (HortoGest.Domain.Fss.Invoicing): o POS calcula e numera sem rede e o servidor confirma.

/** Imposto = ⌈ líquido × taxa ⌉ ao cêntimo, com a taxa em 4 casas decimais (taxContribution da AGT). */
export function taxCeil(net: Cents, percent: number): Cents {
  const num = net * roundHalfUp(percent * 10000);
  const q = Math.floor(num / 1_000_000);
  return q * 1_000_000 === num ? q : q + 1;
}

/** Linha: falha com FSSR-010 se a quantidade não for positiva ou o desconto for inválido. */
export function computeLine(l: LineInput): LineResult {
  if (!(l.quantity > 0)) throw new DomainError([{ ruleId: 'FSSR-010', message: 'A quantidade tem de ser positiva.' }]);
  if (l.discount < 0) throw new DomainError([{ ruleId: 'FSSR-010', message: 'O desconto não pode ser negativo.' }]);
  const net = roundHalfUp(l.quantity * l.unitPriceBase) - l.discount;
  if (net < 0) throw new DomainError([{ ruleId: 'FSSR-010', message: 'O desconto é superior ao valor da linha.' }]);
  return { unitPrice: roundHalfUp(net / l.quantity), netAmount: net, taxAmount: l.taxCode === 'ISE' ? 0 : taxCeil(net, l.taxPercent) };
}

/** FSSR-013: linha isenta com motivo; linha tributada com taxa. */
export function lineViolations(l: LineInput): RuleViolation[] {
  if (l.taxCode === 'ISE' && !l.exemptionCode) return [{ ruleId: 'FSSR-013', message: 'Linha isenta sem código de motivo de isenção.' }];
  if (l.taxCode !== 'ISE' && l.taxPercent <= 0) return [{ ruleId: 'FSSR-013', message: 'Taxa de imposto em falta.' }];
  return [];
}

export interface Totals {
  netTotal: Cents;
  taxPayable: Cents;
  grossTotal: Cents;
}

export function documentTotals(lines: LineResult[]): Totals {
  const netTotal = lines.reduce((a, l) => a + l.netAmount, 0);
  const taxPayable = lines.reduce((a, l) => a + l.taxAmount, 0);
  return { netTotal, taxPayable, grossTotal: netTotal + taxPayable };
}

/** documentNo SAF-T/AGT: "<tipo> <série>/<número>", 8 a 60 caracteres; a série não tem espaços nem «/» (FSSR-004). */
export function formatDocumentNo(type: DocType, seriesCode: string, n: number): string {
  if (!(n > 0) || !Number.isInteger(n)) throw new DomainError([{ ruleId: 'FSSR-004', message: 'Número de documento inválido.' }]);
  if (/[ /]/.test(seriesCode)) throw new DomainError([{ ruleId: 'FSSR-004', message: 'Código de série inválido.' }]);
  const s = `${type} ${seriesCode}/${n}`;
  if (s.length < 8 || s.length > 60) throw new DomainError([{ ruleId: 'FSSR-004', message: 'O número do documento deve ter entre 8 e 60 caracteres.' }]);
  return s;
}

export function parseDocumentNo(s: string): { type: string; series: string; number: number } | null {
  const m = /^([A-Z]{2}) (\S+)\/(\d+)$/.exec(s);
  return m ? { type: m[1], series: m[2], number: Number(m[3]) } : null;
}

export interface Series {
  code: string;
  docType: DocType;
  status: 'REQUESTED' | 'ACTIVE' | 'EXHAUSTED' | 'CLOSED';
  nextNo: number;
  lastNo?: number;
  deviceId?: string;
}

/** Atribui o próximo número da série (FSSR-004): sem falhas, sem reutilização, respeitando a série do dispositivo. */
export function takeNumber(s: Series, type: DocType, deviceId?: string): { number: number; series: Series } {
  if (s.status !== 'ACTIVE') throw new Error(`FSSR-004: série ${s.code} não está ativa.`);
  if (s.docType !== type) throw new Error(`FSSR-004: a série ${s.code} é do tipo ${s.docType}.`);
  if (s.deviceId && s.deviceId !== deviceId) throw new Error('FSSR-004: a série pertence a outro dispositivo.');
  if (s.lastNo !== undefined && s.nextNo > s.lastNo) throw new Error(`FSSR-004: série ${s.code} esgotada.`);
  const number = s.nextNo;
  const nextNo = s.nextNo + 1;
  const status = s.lastNo !== undefined && nextNo > s.lastNo ? 'EXHAUSTED' : s.status;
  return { number, series: { ...s, nextNo, status } };
}

/** Verifica que uma lista de números de uma série é contígua (usado na receção de lotes offline). */
export function findGaps(numbers: number[], firstExpected: number): number[] {
  const set = new Set(numbers);
  const max = Math.max(firstExpected - 1, ...numbers);
  const gaps: number[] = [];
  for (let n = firstExpected; n <= max; n++) if (!set.has(n)) gaps.push(n);
  return gaps;
}

export interface SignableDocument {
  documentNo: string;
  taxRegistrationNumber: string;
  documentType: DocType;
  documentDate: string; // AAAA-MM-DD
  customerTaxID: string;
  customerCountry: string;
  companyName: string;
  documentTotals: { taxPayable: string; netTotal: string; grossTotal: string };
}

export function centsToDecimal(c: Cents): string {
  const neg = c < 0;
  const a = Math.abs(c);
  return `${neg ? '-' : ''}${Math.floor(a / 100)}.${String(a % 100).padStart(2, '0')}`;
}

/** Campos cobertos pela jwsDocumentSignature, na ordem da especificação AGT. */
export function signableFields(d: {
  documentNo: string; taxId: string; type: DocType; date: string; customerTaxId?: string; customerCountry?: string; customerName: string; totals: Totals;
}, genericTaxId = '999999999'): SignableDocument {
  return {
    documentNo: d.documentNo,
    taxRegistrationNumber: d.taxId,
    documentType: d.type,
    documentDate: d.date,
    customerTaxID: d.customerTaxId && d.customerTaxId.trim() !== '' ? d.customerTaxId : genericTaxId,
    customerCountry: d.customerCountry ?? 'AO',
    companyName: d.customerName,
    documentTotals: {
      taxPayable: centsToDecimal(d.totals.taxPayable),
      netTotal: centsToDecimal(d.totals.netTotal),
      grossTotal: centsToDecimal(d.totals.grossTotal),
    },
  };
}

/** Cadeia de integridade local (SHA-256 do documento anterior + campos assinados) — deteta adulteração offline.
 * SHA-256 em TypeScript puro: o Hermes do POS não tem crypto.subtle. Paridade com DocumentSigning.ChainHash (.NET) nos vetores partilhados. */
export function chainHashSync(previousHash: string, doc: SignableDocument): string {
  return sha256Hex(previousHash + '|' + JSON.stringify(doc));
}
export async function chainHash(previousHash: string, doc: SignableDocument): Promise<string> {
  return chainHashSync(previousHash, doc);
}

/** FSSR-008: valor ainda passível de nota de crédito. */
export function creditableRemaining(originalGross: Cents, previousCreditNotes: Cents[]): Cents {
  return originalGross - previousCreditNotes.reduce((a, b) => a + b, 0);
}

/** A AGT aceita no máximo 30 documentos por pedido registarFactura. */
export function batchesForSubmission<T>(docs: T[], max = 30): T[][] {
  const out: T[][] = [];
  for (let i = 0; i < docs.length; i += max) out.push(docs.slice(i, i + max));
  return out;
}
