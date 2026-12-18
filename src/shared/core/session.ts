/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Sessão do tablet: login online (com 2FA) e desbloqueio offline por PIN durante a janela PLTR-002.
import { offlineSessionValid } from "./offline";

export interface SecureKv {
  get(k: string): Promise<string | null>;
  set(k: string, v: string | null): Promise<void>;
}
export type Hasher = (s: string) => Promise<string>;

export class OfflineSession {
  constructor(
    private kv: SecureKv,
    private hash: Hasher,
    private now: () => Date = () => new Date()
  ) {}

  /** Chamado após cada autenticação online bem-sucedida. */
  async markOnlineAuth(username: string, displayName: string) {
    await this.kv.set(
      "session.user",
      JSON.stringify({ username, displayName })
    );
    await this.kv.set("session.onlineAt", this.now().toISOString());
  }
  async user(): Promise<{ username: string; displayName: string } | null> {
    const u = await this.kv.get("session.user");
    return u ? JSON.parse(u) : null;
  }
  async hasPin() {
    return !!(await this.kv.get("session.pin"));
  }

  async setPin(pin: string) {
    if (!/^\d{4,8}$/.test(pin))
      throw new Error("O PIN tem de ter 4 a 8 algarismos.");
    const salt =
      Math.random().toString(36).slice(2) + this.now().getTime().toString(36);
    await this.kv.set(
      "session.pin",
      JSON.stringify({
        salt,
        hash: await this.hash(`${salt}:${pin}`),
        fails: 0,
      })
    );
  }

  /** Desbloqueio offline: PIN correto e dentro das horas de sessão offline; 5 falhas apagam o PIN (obriga a login online). */
  async unlock(
    pin: string,
    offlineHours: number
  ): Promise<"OK" | "WRONG_PIN" | "EXPIRED" | "NO_PIN"> {
    const raw = await this.kv.get("session.pin");
    if (!raw) return "NO_PIN";
    if (
      !offlineSessionValid(
        await this.kv.get("session.onlineAt"),
        offlineHours,
        this.now()
      )
    )
      return "EXPIRED";
    const p = JSON.parse(raw) as { salt: string; hash: string; fails: number };
    if ((await this.hash(`${p.salt}:${pin}`)) === p.hash) {
      await this.kv.set("session.pin", JSON.stringify({ ...p, fails: 0 }));
      return "OK";
    }
    if (p.fails + 1 >= 5) await this.kv.set("session.pin", null);
    else
      await this.kv.set(
        "session.pin",
        JSON.stringify({ ...p, fails: p.fails + 1 })
      );
    return "WRONG_PIN";
  }

  async clear() {
    for (const k of ["session.pin", "session.onlineAt", "session.user"])
      await this.kv.set(k, null);
  }
}
