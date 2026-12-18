/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Armazenamento local offline-first com outbox (ADR-006): cada alteração é gravada localmente e enfileirada;
// a sincronização envia as mutações por ordem, aplica a resposta do servidor (que prevalece) e recebe as alterações.
import { OfflineError, type Mutation, type MutationResult, type SyncApi } from "./api";
import type { SqlDb } from "./db";
import type { RuleViolation } from "./types";
import { uuidv7 } from "./uuid";

export type Row = Record<string, unknown>;
type Op = "I" | "U" | "D";

/** Prefixo das colunas de cada tabela sincronizada (convenção <P>_*) e respetiva chave primária. */
export const TABLES: Record<string, { prefix: string; pk: string }> = {
  FISHING: { prefix: "fis", pk: "fis_uid" },
  FISHING_CREW: { prefix: "fsc", pk: "fsc_uid" },
  FISHING_VISITOR: { prefix: "fsv", pk: "fsv_uid" },
  FISHING_SUPPORT_BOATS: { prefix: "fsb", pk: "fsb_uid" },
  FISHING_DETAILS: { prefix: "fsd", pk: "fsd_uid" },
  FISHING_OPERATION: { prefix: "fop", pk: "fop_uid" },
  FISHING_TANKS_VOLUMES: { prefix: "ftv", pk: "ftv_uid" },
  FISHING_PRODUCTION_ALLOCATIONS: { prefix: "fpa", pk: "fpa_uid" },
  VESSEL_EVENTS: { prefix: "vse", pk: "vse_uid" },
  VESSEL_POSITION: { prefix: "vpo", pk: "vpo_id" },
  // POS (FSS)
  BUYER: { prefix: "buy", pk: "buy_uid" },
  PRODUCT_PRICE: { prefix: "prc", pk: "prc_uid" },
  LANDING: { prefix: "lnd", pk: "lnd_uid" },
  SALES_DOCUMENT: { prefix: "sdc", pk: "sdc_uid" },
  PAYMENT: { prefix: "pay", pk: "pay_uid" },
  CASH_SESSION: { prefix: "css", pk: "css_uid" },
  CASH_MOVEMENT: { prefix: "csm", pk: "csm_uid" },
};
const meta = (table: string) => TABLES[table] ?? { prefix: table.slice(0, 3).toLowerCase(), pk: "id" };

export interface SyncLogEntry { id: string; at: string; tbl: string; key: string; status: "REJECTED" | "CONFLICT"; detail: { violations: RuleViolation[]; conflicts: string[]; changed: Row } }
export interface SyncReport { pushed: number; applied: number; conflicts: number; rejected: number; pulled: number; offline: boolean; error?: string }

interface OutboxRow { seq: number; id: string; tbl: string; key: string; op: Op; changed: string; base: string | null; base_version: number | null; client_at: string; attempts: number }

export class LocalStore {
  private listeners = new Set<() => void>();
  constructor(private db: SqlDb, private now: () => Date = () => new Date()) {}

  /** Subscrição simples para o ecrã se atualizar após alterações locais ou sincronização. */
  subscribe(fn: () => void) { this.listeners.add(fn); return () => { this.listeners.delete(fn); }; }
  private emit() { for (const l of this.listeners) l(); }

  // ------------------------------------------------------------------ leitura
  async get(table: string, key: string): Promise<Row | null> {
    const r = await this.db.all<{ data: string }>("SELECT data FROM rows WHERE tbl = ? AND key = ?", [table, key]);
    return r[0] ? JSON.parse(r[0].data) : null;
  }

  /** Todas as linhas (não eliminadas) de uma tabela, opcionalmente filtradas. Volumes por embarcação são pequenos. */
  async list(table: string, filter?: (r: Row) => boolean, includeDeleted = false): Promise<Row[]> {
    const p = meta(table).prefix;
    const rows = (await this.db.all<{ data: string }>("SELECT data FROM rows WHERE tbl = ?", [table])).map((r) => JSON.parse(r.data) as Row);
    return rows.filter((r) => (includeDeleted || r[`${p}_is_deleted`] !== true) && (!filter || filter(r)));
  }

  async getMeta(k: string) { return (await this.db.all<{ v: string }>("SELECT v FROM meta WHERE k = ?", [k]))[0]?.v ?? null; }
  async setMeta(k: string, v: string | null) {
    if (v === null) await this.db.run("DELETE FROM meta WHERE k = ?", [k]);
    else await this.db.run("INSERT INTO meta (k, v) VALUES (?, ?) ON CONFLICT (k) DO UPDATE SET v = excluded.v", [k, v]);
  }
  async reference<T = unknown>(k: string): Promise<T | null> {
    const r = await this.db.all<{ data: string }>("SELECT data FROM reference WHERE k = ?", [k]);
    return r[0] ? (JSON.parse(r[0].data) as T) : null;
  }
  /** Chaves com mutações ainda por enviar (ex.: documentos do POS emitidos e não confirmados pelo servidor). */
  async pendingKeys(table: string): Promise<Set<string>> {
    return new Set((await this.db.all<{ key: string }>("SELECT key FROM outbox WHERE tbl = ?", [table])).map((r) => r.key));
  }
  /**
   * Apaga os dados locais (registos, outbox, histórico e referência) ao mudar de empresa (ADR-025): cada empresa tem a
   * sua base no servidor e o dispositivo só guarda dados de uma. Mantém as chaves de meta indicadas (ex.: apiUrl).
   */
  async wipe(keepMeta: string[] = ["apiUrl"]) {
    await this.db.tx(async () => {
      for (const t of ["rows", "outbox", "sync_log", "reference"]) await this.db.run(`DELETE FROM ${t}`);
      await this.db.run(`DELETE FROM meta WHERE k NOT IN (${keepMeta.map(() => "?").join(",") || "''"})`, keepMeta);
    });
    this.emit();
  }
  async pendingCount() { return (await this.db.all<{ n: number }>("SELECT COUNT(*) AS n FROM outbox"))[0].n; }
  async syncLog(onlyUnseen = false): Promise<SyncLogEntry[]> {
    const r = await this.db.all<{ id: string; at: string; tbl: string; key: string; status: "REJECTED" | "CONFLICT"; detail: string }>(
      `SELECT id, at, tbl, key, status, detail FROM sync_log ${onlyUnseen ? "WHERE seen = 0" : ""} ORDER BY at DESC LIMIT 100`);
    return r.map((x) => ({ ...x, detail: JSON.parse(x.detail) }));
  }
  async markLogSeen() { await this.db.run("UPDATE sync_log SET seen = 1"); this.emit(); }

  // ------------------------------------------------------------------ escrita local
  /** Insere uma linha nova (chave gerada no dispositivo). */
  async insert(table: string, values: Row, key = uuidv7(this.now().getTime())): Promise<string> {
    const pk = meta(table).pk;
    await this.mutate(table, key, "I", { ...values, ...(pk.endsWith("_uid") ? { [pk]: key } : {}) });
    return key;
  }
  async update(table: string, key: string, changes: Row) { await this.mutate(table, key, "U", changes); }
  async remove(table: string, key: string) { await this.mutate(table, key, "D", {}); }

  private async mutate(table: string, key: string, op: Op, changed: Row) {
    await this.db.tx(async () => {
      const cur = (await this.db.all<{ data: string; server: string | null; version: number | null }>("SELECT data, server, version FROM rows WHERE tbl = ? AND key = ?", [table, key]))[0];
      if (op !== "I" && !cur) throw new Error(`Registo ${table}/${key} inexistente no dispositivo.`);
      const data = { ...(cur ? JSON.parse(cur.data) : {}), ...changed };
      if (op === "D") data[`${meta(table).prefix}_is_deleted`] = true;
      await this.db.run("INSERT INTO rows (tbl, key, data, server, version) VALUES (?, ?, ?, ?, ?) ON CONFLICT (tbl, key) DO UPDATE SET data = excluded.data",
        [table, key, JSON.stringify(data), cur?.server ?? null, cur?.version ?? null]);

      // junta à última mutação pendente se for do mesmo registo (mantém a ordem causal das restantes)
      const last = (await this.db.all<OutboxRow>("SELECT * FROM outbox ORDER BY seq DESC LIMIT 1"))[0];
      if (last && last.tbl === table && last.key === key && last.op !== "D" && op !== "D") {
        await this.db.run("UPDATE outbox SET changed = ? WHERE seq = ?", [JSON.stringify({ ...JSON.parse(last.changed), ...changed }), last.seq]);
      } else {
        // base = o que o dispositivo via (incluindo alterações ainda por enviar): o servidor compara-a com o valor atual
        // para decidir campo a campo (merge a três vias), mesmo quando mutações anteriores já mudaram a versão
        const seen = cur?.server ? (JSON.parse(cur.data) as Row) : null;
        const base = seen ? Object.fromEntries(Object.keys(changed).map((k) => [k, seen[k] ?? null])) : null;
        await this.db.run("INSERT INTO outbox (id, tbl, key, op, changed, base, base_version, client_at) VALUES (?, ?, ?, ?, ?, ?, ?, ?)",
          [uuidv7(this.now().getTime()), table, key, op, JSON.stringify(changed), base ? JSON.stringify(base) : null, cur?.version ?? null, this.now().toISOString()]);
      }
    });
    this.emit();
  }

  // ------------------------------------------------------------------ sincronização
  private syncing: Promise<SyncReport> | null = null;

  /** Envia as mutações pendentes e recebe as alterações do servidor. Chamadas concorrentes partilham a mesma execução. */
  sync(api: SyncApi): Promise<SyncReport> {
    this.syncing ??= this.doSync(api).finally(() => { this.syncing = null; });
    return this.syncing;
  }

  private async doSync(api: SyncApi): Promise<SyncReport> {
    const report: SyncReport = { pushed: 0, applied: 0, conflicts: 0, rejected: 0, pulled: 0, offline: false };
    try {
      await this.push(api, report);
      await this.pull(api, report);
      await this.setMeta("lastSyncAt", this.now().toISOString());
    } catch (e) {
      if (e instanceof OfflineError) report.offline = true;
      else report.error = e instanceof Error ? e.message : String(e);
    }
    this.emit();
    return report;
  }

  async push(api: SyncApi, report: SyncReport) {
    for (;;) {
      const batch = await this.db.all<OutboxRow>("SELECT * FROM outbox ORDER BY seq LIMIT 50");
      if (batch.length === 0) return;
      const mutations: Mutation[] = batch.map((m) => ({
        mutationUid: m.id, table: m.tbl, key: m.key, op: m.op, baseVersion: m.base_version, changed: JSON.parse(m.changed),
        base: m.base ? JSON.parse(m.base) : null, clientAt: m.client_at,
      }));
      let results: MutationResult[];
      try {
        results = await api.push(mutations);
      } catch (e) {
        await this.db.run(`UPDATE outbox SET attempts = attempts + 1, last_error = ? WHERE seq IN (${batch.map((b) => b.seq).join(",")})`, [e instanceof Error ? e.message : String(e)]);
        throw e;
      }
      report.pushed += batch.length;
      await this.db.tx(async () => {
        for (const r of results) {
          const m = batch.find((b) => b.id === r.mutationUid);
          if (!m) continue;
          await this.db.run("DELETE FROM outbox WHERE seq = ?", [m.seq]);
          if (r.status === "APPLIED") report.applied++;
          if (r.status === "CONFLICT") report.conflicts++;
          if (r.status === "REJECTED") report.rejected++;
          if (m.tbl === "VESSEL_POSITION" && r.status !== "REJECTED") await this.db.run("DELETE FROM rows WHERE tbl = ? AND key = ?", [m.tbl, m.key]);  // só-de-envio
          else if (r.row) await this.acceptServerRow(m.tbl, m.key, r.row);
          else if (r.status === "REJECTED") await this.discardLocal(m.tbl, m.key, m.op);
          if (r.status !== "APPLIED")
            await this.db.run("INSERT INTO sync_log (id, at, tbl, key, status, detail) VALUES (?, ?, ?, ?, ?, ?)",
              [m.id, this.now().toISOString(), m.tbl, m.key, r.status, JSON.stringify({ violations: r.ruleViolations, conflicts: r.conflicts, changed: JSON.parse(m.changed) })]);
        }
      });
      if (results.length < batch.length) return;   // o servidor só processa um lote máximo; o resto fica para a próxima
    }
  }

  async pull(api: SyncApi, report: SyncReport) {
    let since = Number((await this.getMeta("pullSince")) ?? 0);
    for (;;) {
      const p = await api.pull(since, 500);
      await this.db.tx(async () => {
        for (const c of p.changes) {
          if (c.table === "VESSEL_POSITION") continue;   // as posições não voltam ao tablet
          const key = String(c.row[meta(c.table).pk]);
          await this.acceptServerRow(c.table, key, c.row);
        }
        await this.setMeta("pullSince", String(p.nextSince));
      });
      report.pulled += p.changes.length;
      since = p.nextSince;
      if (!p.hasMore) return;
    }
  }

  async refreshReference(api: SyncApi) {
    const ref = await api.reference();
    await this.db.tx(async () => {
      for (const [k, v] of Object.entries(ref))
        await this.db.run("INSERT INTO reference (k, data) VALUES (?, ?) ON CONFLICT (k) DO UPDATE SET data = excluded.data", [k, JSON.stringify(v)]);
    });
    this.emit();
  }

  /** O servidor prevalece; as alterações locais ainda por enviar são reaplicadas por cima (rebase). */
  private async acceptServerRow(table: string, key: string, row: Row) {
    const p = meta(table).prefix;
    const pending = await this.db.all<{ changed: string; op: Op }>("SELECT changed, op FROM outbox WHERE tbl = ? AND key = ? ORDER BY seq", [table, key]);
    const data = pending.reduce<Row>((acc, m) => ({ ...acc, ...JSON.parse(m.changed), ...(m.op === "D" ? { [`${p}_is_deleted`]: true } : {}) }), { ...row });
    const version = typeof row[`${p}_row_version`] === "number" ? (row[`${p}_row_version`] as number) : null;
    await this.db.run("INSERT INTO rows (tbl, key, data, server, version) VALUES (?, ?, ?, ?, ?) ON CONFLICT (tbl, key) DO UPDATE SET data = excluded.data, server = excluded.server, version = excluded.version",
      [table, key, JSON.stringify(data), JSON.stringify(row), version]);
  }

  private async discardLocal(table: string, key: string, op: Op) {
    const cur = (await this.db.all<{ server: string | null }>("SELECT server FROM rows WHERE tbl = ? AND key = ?", [table, key]))[0];
    if (op === "I" && !cur?.server) await this.db.run("DELETE FROM rows WHERE tbl = ? AND key = ?", [table, key]);
    else if (cur?.server) await this.acceptServerRow(table, key, JSON.parse(cur.server));
  }
}
