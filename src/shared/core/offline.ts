/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** PLTR-002: a sessão offline (desbloqueio por PIN) só vale durante N horas após a última autenticação online. */
export function offlineSessionValid(
  lastOnlineAuthAt: string | null,
  hours: number,
  now = new Date()
) {
  if (!lastOnlineAuthAt) return false;
  return now.getTime() - Date.parse(lastOnlineAuthAt) <= hours * 3_600_000;
}
