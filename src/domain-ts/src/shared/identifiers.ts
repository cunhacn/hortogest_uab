/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/** Validação de identificadores segundo normas públicas (IMO, ITU-R M.585, ISO 13616, ITU-T E.164). */

/** Número IMO: 7 dígitos; soma dos 6 primeiros com pesos 7..2; o último dígito da soma é o dígito de controlo. */
export function isValidImo(imo: string): boolean {
  const s = imo.replace(/^IMO\s*/i, "");
  if (!/^\d{7}$/.test(s)) return false;
  let sum = 0;
  for (let i = 0; i < 6; i++) sum += Number(s[i]) * (7 - i);
  return sum % 10 === Number(s[6]);
}

/** MMSI de navio: 9 dígitos começados pelo MID do país de bandeira (ex.: 603 Angola). */
export function isValidShipMmsi(
  mmsi: string,
  allowedMids: string[] = []
): boolean {
  if (!/^[2-7]\d{8}$/.test(mmsi)) return false;
  return allowedMids.length === 0 || allowedMids.includes(mmsi.slice(0, 3));
}

/** IBAN: ISO 13616 com verificação ISO 7064 mod 97-10. */
export function isValidIban(iban: string): boolean {
  const s = iban.replace(/\s+/g, "").toUpperCase();
  if (!/^[A-Z]{2}\d{2}[A-Z0-9]{11,30}$/.test(s)) return false;
  if (s.startsWith("AO") && s.length !== 25) return false;
  const rearranged = s.slice(4) + s.slice(0, 4);
  let rem = 0;
  for (const ch of rearranged) {
    const digits = /[A-Z]/.test(ch) ? String(ch.charCodeAt(0) - 55) : ch;
    for (const d of digits) rem = (rem * 10 + Number(d)) % 97;
  }
  return rem === 1;
}

/** Telefone no formato internacional E.164 (+ seguido de 7 a 15 dígitos). */
export function isE164(phone: string): boolean {
  return /^\+[1-9]\d{6,14}$/.test(phone);
}

/** Normaliza um número angolano local (9 dígitos começados por 9) para E.164 (+244...). */
export function toAngolaE164(local: string): string | null {
  const d = local.replace(/[\s-]/g, "");
  if (/^\+2449\d{8}$/.test(d)) return d;
  if (/^2449\d{8}$/.test(d)) return "+" + d;
  if (/^9\d{8}$/.test(d)) return "+244" + d;
  return null;
}
