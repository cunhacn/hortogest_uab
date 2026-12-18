/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Formatação pt-AO (datas no fuso de Luanda, números com espaço de milhares e vírgula decimal).
const TZ = "Africa/Luanda";
const dt = new Intl.DateTimeFormat("pt-PT", {
  timeZone: TZ,
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit",
});
const d = new Intl.DateTimeFormat("pt-PT", {
  timeZone: TZ,
  day: "2-digit",
  month: "2-digit",
  year: "numeric",
});
const dm = new Intl.DateTimeFormat("pt-PT", {
  timeZone: TZ,
  day: "2-digit",
  month: "2-digit",
  hour: "2-digit",
  minute: "2-digit",
});
const hm = new Intl.DateTimeFormat("pt-PT", {
  timeZone: TZ,
  hour: "2-digit",
  minute: "2-digit",
});

const parse = (v: string | Date) =>
  v instanceof Date ? v : new Date(v.length === 10 ? `${v}T00:00:00` : v);
export const fmtDateTime = (v?: string | Date | null) =>
  v ? dt.format(parse(v)) : "—";
export const fmtDate = (v?: string | Date | null) =>
  v ? d.format(parse(v)) : "—";
export const fmtShort = (v?: string | Date | null) =>
  v ? dm.format(parse(v)) : "—";
export const fmtTime = (v?: string | Date | null) =>
  v ? hm.format(parse(v)) : "—";

export function fmtNum(v: number | null | undefined, digits = 0) {
  if (v === null || v === undefined || Number.isNaN(v)) return "—";
  return new Intl.NumberFormat("pt-PT", {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits,
  }).format(v);
}

export function fmtMoney(v: number | null | undefined, currency = "AOA") {
  if (v === null || v === undefined) return "—";
  const sym: Record<string, string> = { AOA: "Kz", EUR: "€", USD: "US$" };
  return `${fmtNum(v, 2)} ${sym[currency] ?? currency}`;
}

/** Dias até uma data (negativo se já passou). */
export function daysUntil(v: string, now = new Date()) {
  const t = parse(v).getTime();
  return Math.ceil(
    (t - new Date(now.getFullYear(), now.getMonth(), now.getDate()).getTime()) /
      86_400_000
  );
}

/** Valor para <input type="datetime-local"> no fuso de Luanda (UTC+1, sem hora de verão). */
export function toLocalInput(v?: string | Date | null) {
  if (!v) return "";
  const t = new Date(parse(v).getTime() + 60 * 60_000);
  return t.toISOString().slice(0, 16);
}
export function fromLocalInput(v: string) {
  return new Date(new Date(`${v}:00Z`).getTime() - 60 * 60_000).toISOString();
}

export const FISHING_STATUS: Record<string, { label: string; chip: string }> = {
  PLANNED: { label: "Planeada", chip: "b" },
  PENDING: { label: "Pendente", chip: "a" },
  IN_PROGRESS: { label: "Em curso", chip: "g" },
  COMPLETED: { label: "Concluída", chip: "n" },
  CANCELLED: { label: "Cancelada", chip: "r" },
};
export const RISK: Record<string, { label: string; chip: string }> = {
  GREEN: { label: "Risco verde", chip: "g" },
  AMBER: { label: "Risco amarelo", chip: "a" },
  RED: { label: "Risco vermelho", chip: "r" },
};
