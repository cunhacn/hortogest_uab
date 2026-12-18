/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Adaptador SqlDb sobre expo-sqlite (SQLite no dispositivo, modo WAL). Transações aninhadas por SAVEPOINT.
import * as SQLite from "expo-sqlite";
import { migrate, type SqlDb, type SqlParam } from "../../../shared/core/db";

export async function openDeviceDb(name = "hortogest-pos.db"): Promise<SqlDb> {
  const d = await SQLite.openDatabaseAsync(name);
  await d.execAsync("PRAGMA journal_mode = WAL; PRAGMA foreign_keys = ON;");
  let depth = 0;
  // fila: o SQLite tem uma única ligação; as transações não podem intercalar-se
  let queue: Promise<unknown> = Promise.resolve();
  const db: SqlDb = {
    exec: (sql) => d.execAsync(sql),
    run: async (sql, params: SqlParam[] = []) => { await d.runAsync(sql, params); },
    all: <T,>(sql: string, params: SqlParam[] = []) => d.getAllAsync<T>(sql, params),
    tx<T>(fn: () => Promise<T>): Promise<T> {
      const body = async () => {
        const sp = `sp${depth++}`;
        await d.execAsync(`SAVEPOINT ${sp}`);
        try { const r = await fn(); await d.execAsync(`RELEASE ${sp}`); return r; }
        catch (e) { await d.execAsync(`ROLLBACK TO ${sp}; RELEASE ${sp}`); throw e; }
        finally { depth--; }
      };
      if (depth > 0) return body();               // transação aninhada: já estamos dentro da fila
      const p = queue.then(body, body);
      queue = p.catch(() => undefined);
      return p;
    },
  };
  await migrate(db);
  return db;
}
