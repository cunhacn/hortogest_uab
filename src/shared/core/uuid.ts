/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// UUID v7 (RFC 9562): ordenável no tempo — as chaves geradas offline no tablet são as chaves definitivas no servidor.
let random: (n: number) => Uint8Array = (n) => {
  const b = new Uint8Array(n);
  globalThis.crypto.getRandomValues(b);
  return b;
};

/** No dispositivo é injetado o gerador do expo-crypto. */
export function setRandomSource(fn: (n: number) => Uint8Array) {
  random = fn;
}

export function uuidv7(now = Date.now()): string {
  const b = random(16);
  const ts = BigInt(now);
  for (let i = 0; i < 6; i++)
    b[i] = Number((ts >> BigInt(8 * (5 - i))) & 0xffn);
  b[6] = (b[6] & 0x0f) | 0x70;
  b[8] = (b[8] & 0x3f) | 0x80;
  const h = Array.from(b, (x) => x.toString(16).padStart(2, "0")).join("");
  return `${h.slice(0, 8)}-${h.slice(8, 12)}-${h.slice(12, 16)}-${h.slice(
    16,
    20
  )}-${h.slice(20)}`;
}
