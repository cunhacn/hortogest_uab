/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Abstração mínima de SQLite: no dispositivo usa expo-sqlite; nos testes usa node:sqlite.
export type SqlParam = string | number | null;

export interface SqlDb {
  exec(sql: string): Promise<void>;
  run(sql: string, params?: SqlParam[]): Promise<void>;
  all<T>(sql: string, params?: SqlParam[]): Promise<T[]>;
  /** Executa fn numa transação (tudo ou nada). */
  tx<T>(fn: () => Promise<T>): Promise<T>;
}

/** Esquema local (versão 1). As linhas do servidor guardam-se como JSON — o servidor é a fonte da estrutura. */
export const LOCAL_SCHEMA = `
CREATE TABLE IF NOT EXISTS meta (k TEXT PRIMARY KEY, v TEXT);
-- data: vista local (servidor + alterações pendentes); server: última versão confirmada pelo servidor
CREATE TABLE IF NOT EXISTS rows (tbl TEXT NOT NULL, key TEXT NOT NULL, data TEXT NOT NULL, server TEXT, version INTEGER, PRIMARY KEY (tbl, key));
CREATE TABLE IF NOT EXISTS outbox (
  seq INTEGER PRIMARY KEY AUTOINCREMENT, id TEXT NOT NULL UNIQUE, tbl TEXT NOT NULL, key TEXT NOT NULL, op TEXT NOT NULL,
  changed TEXT NOT NULL, base TEXT, base_version INTEGER, client_at TEXT NOT NULL, attempts INTEGER NOT NULL DEFAULT 0, last_error TEXT);
CREATE INDEX IF NOT EXISTS ix_outbox_key ON outbox (tbl, key);
-- resultado das mutações recusadas ou em conflito, para o mestre rever
CREATE TABLE IF NOT EXISTS sync_log (id TEXT PRIMARY KEY, at TEXT NOT NULL, tbl TEXT NOT NULL, key TEXT NOT NULL, status TEXT NOT NULL, detail TEXT, seen INTEGER NOT NULL DEFAULT 0);
CREATE TABLE IF NOT EXISTS reference (k TEXT PRIMARY KEY, data TEXT NOT NULL);
`;

export async function migrate(db: SqlDb) {
  await db.exec(LOCAL_SCHEMA);
}
