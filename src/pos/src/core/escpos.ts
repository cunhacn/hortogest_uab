/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Talão ESC/POS para impressora térmica de 58 mm (Sunmi V2 PRO: 384 pontos, fonte A 12×24 → 32 colunas).
// O mesmo modelo gera a pré-visualização em texto no ecrã e os bytes para a impressora.
import { qrPayload, shortSignature, printedSignature, type Issuer, type JournalDoc } from "./pos";

export const COLS = 32;
export type Encoding = "cp860" | "utf8";

type Item =
  | { t: "text"; s: string; align?: "L" | "C" | "R"; bold?: boolean; big?: boolean }
  | { t: "lr"; l: string; r: string; bold?: boolean }
  | { t: "hr" }
  | { t: "qr"; data: string }
  | { t: "feed"; n: number };

const DOC_NAME: Record<string, string> = { FR: "FATURA-RECIBO", FT: "FATURA", RC: "RECIBO", NC: "NOTA DE CREDITO", ND: "NOTA DE DEBITO" };
const money = (v: number) => v.toFixed(2).replace(".", ",").replace(/\B(?=(\d{3})+(?!\d))/g, ".");
const qty = (v: number) => (Number.isInteger(v) ? String(v) : v.toFixed(2).replace(".", ","));
const dt = (iso: string) => { const d = new Date(Date.parse(iso) + 3_600_000); const p = (n: number) => String(n).padStart(2, "0"); return `${p(d.getUTCDate())}/${p(d.getUTCMonth() + 1)}/${d.getUTCFullYear()} ${p(d.getUTCHours())}:${p(d.getUTCMinutes())}`; };

/** Quebra texto em linhas de no máximo `w` colunas, por palavras. */
export function wrap(s: string, w = COLS): string[] {
  const out: string[] = [];
  let cur = "";
  for (const word of s.split(/\s+/).filter(Boolean)) {
    if (word.length > w) { if (cur) out.push(cur); for (let i = 0; i < word.length; i += w) out.push(word.slice(i, i + w)); cur = ""; continue; }
    if ((cur ? cur.length + 1 : 0) + word.length > w) { out.push(cur); cur = word; } else cur = cur ? `${cur} ${word}` : word;
  }
  if (cur) out.push(cur);
  return out.length ? out : [""];
}

/** Conteúdo do talão (campos do Regime Jurídico das Faturas, versão resumida para o talão). */
export function receiptModel(d: JournalDoc, issuer: Issuer, copyLabel: string): Item[] {
  const it: Item[] = [];
  it.push({ t: "text", s: issuer.name, align: "C", bold: true });
  for (const l of wrap(issuer.address)) it.push({ t: "text", s: l, align: "C" });
  it.push({ t: "text", s: `NIF ${issuer.taxId}`, align: "C" });
  it.push({ t: "hr" });
  it.push({ t: "text", s: DOC_NAME[d.docType] ?? d.docType, align: "C", bold: true, big: true });
  it.push({ t: "text", s: d.documentNo, align: "C", bold: true });
  it.push({ t: "text", s: copyLabel, align: "C" });
  it.push({ t: "lr", l: "Data", r: dt(d.issuedAt) });
  if (d.dueDate) it.push({ t: "lr", l: "Vencimento", r: d.dueDate.split("-").reverse().join("/") });
  it.push({ t: "hr" });
  for (const l of wrap(`Cliente: ${d.customerName}`)) it.push({ t: "text", s: l });
  it.push({ t: "text", s: `NIF: ${d.customerTaxId === issuer.genericTaxId ? "Consumidor final" : d.customerTaxId}` });
  it.push({ t: "hr" });
  if (d.kind === "SALE") {
    for (const l of d.lines) {
      for (const w of wrap(l.name)) it.push({ t: "text", s: w });
      it.push({ t: "lr", l: `  ${qty(l.quantity)} ${l.uom} x ${money(l.unitPrice)}`, r: `${money(l.net)} ${l.taxPercent}%` });
      if (l.exemptionCode) it.push({ t: "text", s: `  Isento: ${l.exemptionCode}` });
    }
    it.push({ t: "hr" });
    it.push({ t: "lr", l: "Total iliquido", r: money(d.totals.net) });
    it.push({ t: "lr", l: "IVA", r: money(d.totals.tax) });
  } else {
    for (const a of d.allocations) it.push({ t: "lr", l: a.documentNo, r: money(a.amount) });
    it.push({ t: "hr" });
  }
  it.push({ t: "lr", l: "TOTAL Kz", r: money(d.totals.gross), bold: true });
  for (const p of d.payments) it.push({ t: "lr", l: `${p.name}${p.reference ? ` ${p.reference}` : ""}`.slice(0, 20), r: money(p.amount) });
  if (d.landingCode) it.push({ t: "text", s: `Lote ${d.landingCode}` });
  it.push({ t: "text", s: `Operador: ${d.operator}` });
  it.push({ t: "hr" });
  it.push({ t: "qr", data: qrPayload(d, issuer) });
  const sig = shortSignature(printedSignature(d));
  for (const l of wrap(`${sig} - Processado por programa validado n.º ${issuer.validationNo || "(a atribuir)"} ${issuer.software}`)) it.push({ t: "text", s: l, align: "C" });
  if (d.contingency) for (const l of wrap("Emitido em contingencia (sem ligacao). Comunicado a AGT apos restabelecimento.")) it.push({ t: "text", s: l, align: "C" });
  it.push({ t: "feed", n: 4 });
  return it;
}

const pad = (s: string, align: "L" | "C" | "R" = "L") => {
  const t = s.slice(0, COLS);
  if (align === "L") return t;
  const gap = COLS - t.length;
  return align === "R" ? " ".repeat(gap) + t : " ".repeat(Math.floor(gap / 2)) + t;
};
const lr = (l: string, r: string) => { const room = COLS - r.length - 1; return (l.length > room ? l.slice(0, room) : l).padEnd(room) + " " + r; };

/** Pré-visualização em texto monoespaçado (ecrã do POS e testes). */
export function receiptText(items: Item[]): string {
  const out: string[] = [];
  for (const i of items) {
    if (i.t === "text") out.push(pad(i.s, i.align));
    else if (i.t === "lr") out.push(lr(i.l, i.r));
    else if (i.t === "hr") out.push("-".repeat(COLS));
    else if (i.t === "qr") out.push(pad("[QR]", "C"));
  }
  return out.join("\n");
}

// ------------------------------------------------------------------ bytes ESC/POS
const CP860: Record<string, number> = {
  Ç: 0x80, ü: 0x81, é: 0x82, â: 0x83, ã: 0x84, à: 0x85, Á: 0x86, ç: 0x87, ê: 0x88, Ê: 0x89, è: 0x8a, Í: 0x8b, Ô: 0x8c, ì: 0x8d, Ã: 0x8e, Â: 0x8f,
  É: 0x90, À: 0x91, È: 0x92, ô: 0x93, õ: 0x94, ò: 0x95, Ú: 0x96, ù: 0x97, Ì: 0x98, Õ: 0x99, Ü: 0x9a, Ù: 0x9d, Ó: 0x9f,
  á: 0xa0, í: 0xa1, ó: 0xa2, ú: 0xa3, ñ: 0xa4, Ñ: 0xa5, ª: 0xa6, º: 0xa7, Ò: 0xa9,
};
const FALLBACK: Record<string, string> = { "—": "-", "–": "-", "·": ".", "×": "x", "“": '"', "”": '"', "‘": "'", "’": "'", "…": "...", "€": "EUR", " ": " " };

/** Codifica para a página de código CP860 (português) — caracteres sem correspondência são substituídos. */
export function encodeCp860(s: string): number[] {
  const out: number[] = [];
  for (const ch of s) {
    const c = ch.codePointAt(0)!;
    if (c >= 0x20 && c < 0x7f) out.push(c);
    else if (CP860[ch] !== undefined) out.push(CP860[ch]);
    else if (FALLBACK[ch]) out.push(...FALLBACK[ch].split("").map((x) => x.charCodeAt(0)));
    else out.push(0x3f);
  }
  return out;
}

const ESC = 0x1b, GS = 0x1d, LF = 0x0a;

/** Bytes ESC/POS do talão. `encoding`: CP860 (ESC t 3) para impressoras ESC/POS genéricas; UTF-8 para a impressora interna Sunmi (a confirmar no equipamento). */
export function receiptBytes(items: Item[], encoding: Encoding = "cp860"): Uint8Array {
  const b: number[] = [ESC, 0x40];                                   // ESC @ — inicializar
  if (encoding === "cp860") b.push(ESC, 0x74, 3);                    // ESC t 3 — CP860
  const text = (s: string) => (encoding === "cp860" ? encodeCp860(s) : Array.from(new TextEncoder().encode(s)));
  const align = (a: "L" | "C" | "R" = "L") => b.push(ESC, 0x61, a === "L" ? 0 : a === "C" ? 1 : 2);
  for (const i of items) {
    if (i.t === "text") {
      align(i.align);
      if (i.bold) b.push(ESC, 0x45, 1);
      if (i.big) b.push(GS, 0x21, 0x11);                             // GS ! — altura e largura duplas
      b.push(...text(i.big ? i.s.slice(0, COLS / 2) : i.s.slice(0, COLS)), LF);
      if (i.big) b.push(GS, 0x21, 0);
      if (i.bold) b.push(ESC, 0x45, 0);
    } else if (i.t === "lr") {
      align("L");
      if (i.bold) b.push(ESC, 0x45, 1);
      b.push(...text(lr(i.l, i.r)), LF);
      if (i.bold) b.push(ESC, 0x45, 0);
    } else if (i.t === "hr") {
      align("L"); b.push(...text("-".repeat(COLS)), LF);
    } else if (i.t === "qr") {
      const data = Array.from(new TextEncoder().encode(i.data));
      const len = data.length + 3;
      align("C");
      b.push(GS, 0x28, 0x6b, 4, 0, 0x31, 0x41, 0x32, 0);              // modelo 2
      b.push(GS, 0x28, 0x6b, 3, 0, 0x31, 0x43, 5);                    // módulo 5 pontos
      b.push(GS, 0x28, 0x6b, 3, 0, 0x31, 0x45, 0x31);                 // correção de erros M
      b.push(GS, 0x28, 0x6b, len & 0xff, len >> 8, 0x31, 0x50, 0x30, ...data);  // guardar dados
      b.push(GS, 0x28, 0x6b, 3, 0, 0x31, 0x51, 0x30, LF);             // imprimir
    } else if (i.t === "feed") {
      b.push(ESC, 0x64, i.n);                                        // ESC d n — avançar n linhas (a V2 PRO não tem guilhotina)
    }
  }
  return new Uint8Array(b);
}
