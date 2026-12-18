/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Adaptador SqlDb sobre node:sqlite (o mesmo dialeto SQLite do expo-sqlite) para testar a lógica offline em Node.
import { DatabaseSync } from "node:sqlite";
import { migrate, type SqlDb, type SqlParam } from "../../shared/core/db";

export async function memDb(): Promise<SqlDb> {
  const d = new DatabaseSync(":memory:");
  let depth = 0;
  const db: SqlDb = {
    async exec(sql) { d.exec(sql); },
    async run(sql, params: SqlParam[] = []) { d.prepare(sql).run(...params); },
    async all<T>(sql: string, params: SqlParam[] = []) { return d.prepare(sql).all(...params) as T[]; },
    async tx(fn) {
      const sp = `sp${depth++}`;
      d.exec(`SAVEPOINT ${sp}`);
      try { const r = await fn(); d.exec(`RELEASE ${sp}`); return r; }
      catch (e) { d.exec(`ROLLBACK TO ${sp}`); d.exec(`RELEASE ${sp}`); throw e; }
      finally { depth--; }
    },
  };
  await migrate(db);
  return db;
}
