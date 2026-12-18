/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
export const STATUS: Record<
  string,
  { label: string; chip: "g" | "a" | "r" | "b" | "n" }
> = {
  PLANNED: { label: "Planeada", chip: "b" },
  PENDING: { label: "Pendente", chip: "a" },
  IN_PROGRESS: { label: "Em curso", chip: "g" },
  COMPLETED: { label: "Concluída", chip: "n" },
  CANCELLED: { label: "Cancelada", chip: "r" },
};

/** Data/hora curta no fuso de Luanda (UTC+1). */
export function fmt(v: unknown) {
  if (!v) return "—";
  const d = new Date(Date.parse(String(v)) + 3600_000);
  const p = (n: number) => String(n).padStart(2, "0");
  return `${p(d.getUTCDate())}/${p(d.getUTCMonth() + 1)} ${p(
    d.getUTCHours()
  )}:${p(d.getUTCMinutes())}`;
}

export const num = (v: string) =>
  v.trim() === "" ? null : Number(v.replace(",", "."));
export const fmtN = (v: number, d = 0) =>
  v
    .toFixed(d)
    .replace(".", ",")
    .replace(/\B(?=(\d{3})+(?!\d))/g, " ");
