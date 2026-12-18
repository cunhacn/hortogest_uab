/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Montante em Kz com espaço de milhares e vírgula decimal (pt-AO). */
export const kz = (v: number) =>
  `${v
    .toFixed(2)
    .replace(".", ",")
    .replace(/\B(?=(\d{3})+(?!\d))/g, " ")} Kz`;
export const num = (v: string) =>
  v.trim() === "" ? null : Number(v.replace(/\s/g, "").replace(",", "."));

/** Converte o texto escrito em número de caixas (inteiro ≥ 0; não se vende meia caixa); vazio conta como 0; null se inválido. */
export function parseQty(t: string): number | null {
  const v = t.trim();
  if (v === "") return 0;
  return /^\d+$/.test(v) ? Number(v) : null;
}

/** Data/hora curta no fuso de Luanda (UTC+1). */
export function fmt(v: unknown) {
  if (!v) return "—";
  const d = new Date(Date.parse(String(v)) + 3600_000);
  const p = (n: number) => String(n).padStart(2, "0");
  return `${p(d.getUTCDate())}/${p(d.getUTCMonth() + 1)} ${p(
    d.getUTCHours()
  )}:${p(d.getUTCMinutes())}`;
}
