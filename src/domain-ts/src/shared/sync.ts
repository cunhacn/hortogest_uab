/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
/**
 * Sincronização offline-first (FPS-RN-003, FSS-RN-003, PLTR-005).
 * - Cada mutação nasce no dispositivo com um UUID próprio (idempotência no servidor).
 * - Pull incremental pelo CHANGE_LOG (versão global monotónica).
 * - Conflitos: dados fiscais são autoritativos no servidor; nos restantes aplica-se
 *   "last-writer-wins" por campo, apenas para os campos que o dispositivo alterou.
 */

export type Row = Record<string, unknown>;

export interface ClientMutation {
  mutationUid: string;
  table: string;
  key: string;
  baseVersion: number | null; // versão do servidor conhecida pelo dispositivo
  changed: Row; // apenas os campos alterados no dispositivo
  clientAt: string; // ISO 8601
}

export interface ServerRow {
  version: number;
  data: Row;
  fieldUpdatedAt: Record<string, string>; // ISO 8601 por campo
}

export const SERVER_AUTHORITATIVE_TABLES = new Set([
  "SALES_DOCUMENT",
  "SALES_DOCUMENT_LINE",
  "INVOICE_SERIES",
  "VESSEL_PARTNERS",
  "PRODUCT_PRICE",
]);

export interface MergeResult {
  status: "APPLIED" | "CONFLICT" | "REJECTED";
  data: Row;
  conflicts: string[];
}

export function merge(
  server: ServerRow | null,
  m: ClientMutation
): MergeResult {
  if (!server)
    return { status: "APPLIED", data: { ...m.changed }, conflicts: [] };
  if (m.baseVersion === server.version)
    return {
      status: "APPLIED",
      data: { ...server.data, ...m.changed },
      conflicts: [],
    };
  if (SERVER_AUTHORITATIVE_TABLES.has(m.table)) {
    return {
      status: "REJECTED",
      data: server.data,
      conflicts: Object.keys(m.changed),
    };
  }
  const data: Row = { ...server.data };
  const conflicts: string[] = [];
  for (const [field, value] of Object.entries(m.changed)) {
    const serverAt = server.fieldUpdatedAt[field];
    if (serverAt && serverAt > m.clientAt) {
      if (server.data[field] !== value) conflicts.push(field); // servidor mais recente ganha
    } else {
      data[field] = value;
    }
  }
  return { status: conflicts.length ? "CONFLICT" : "APPLIED", data, conflicts };
}

/** Fila local de mutações pendentes, com deduplicação por mutationUid e ordem de criação preservada. */
export class OutboxQueue {
  private items = new Map<string, ClientMutation>();

  enqueue(m: ClientMutation): void {
    if (!this.items.has(m.mutationUid)) this.items.set(m.mutationUid, m);
  }

  /** Lote para envio (tamanho limitado para redes 3G). */
  nextBatch(max = 50): ClientMutation[] {
    return [...this.items.values()].slice(0, max);
  }

  acknowledge(uids: string[]): void {
    for (const u of uids) this.items.delete(u);
  }

  get size(): number {
    return this.items.size;
  }
}
