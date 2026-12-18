/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Cliente da API para as apps offline (tablet de bordo e POS): tokens bearer (com renovação), cabeçalhos X-Device-Id e
// X-Tenant (código da empresa, ADR-020), Problem Details.
import type { RuleViolation } from "./types";

export class ApiError extends Error {
  constructor(
    readonly status: number,
    message: string,
    readonly violations: RuleViolation[] = [],
    readonly detail?: string
  ) {
    super(message);
  }
}
export class OfflineError extends Error {
  constructor(cause: unknown) {
    super("Sem ligação ao servidor.");
    this.cause = cause;
  }
}

export interface Tokens {
  accessToken: string;
  refreshToken: string;
  expiresAt: number;
}
export interface TokenStore {
  load(): Promise<Tokens | null>;
  save(t: Tokens | null): Promise<void>;
}

export interface Mutation {
  mutationUid: string;
  table: string;
  key: string;
  op: "I" | "U" | "D";
  baseVersion: number | null;
  changed: Record<string, unknown>;
  base: Record<string, unknown> | null;
  clientAt: string;
}
export interface MutationResult {
  mutationUid: string;
  status: "APPLIED" | "CONFLICT" | "REJECTED";
  serverVersion: number | null;
  row: Record<string, unknown> | null;
  ruleViolations: RuleViolation[];
  conflicts: string[];
}
export interface PullChange {
  chgId: number;
  table: string;
  op: string;
  row: Record<string, unknown>;
}
export interface PullResponse {
  changes: PullChange[];
  nextSince: number;
  hasMore: boolean;
}

export interface SyncApi {
  push(mutations: Mutation[]): Promise<MutationResult[]>;
  pull(since: number, limit?: number): Promise<PullResponse>;
  reference(): Promise<Record<string, unknown>>;
}

/** Dados públicos de uma empresa (GET /tenant/{código}). */
export interface TenantInfo {
  code: string;
  name: string;
  logoUrl: string;
  hasLogo: boolean;
  primaryColor: string | null;
  status: string;
}

export class ApiClient implements SyncApi {
  constructor(
    private baseUrl: string,
    private deviceId: string,
    private tokens: TokenStore,
    private fetchFn: typeof fetch = fetch,
    private tenantCode: string | null = null
  ) {}

  /** Empresa a que os pedidos se dirigem (cabeçalho X-Tenant). */
  get tenant() {
    return this.tenantCode;
  }
  setTenant(code: string | null) {
    this.tenantCode = code ? code.trim().toLowerCase() : null;
  }

  /** Valida o código da empresa e devolve o nome e o logótipo (sem autenticação). */
  async tenantInfo(code: string): Promise<TenantInfo> {
    const res = await this.raw(
      "GET",
      `/tenant/${encodeURIComponent(code.trim().toLowerCase())}`,
      undefined,
      false
    );
    return (await res.json()) as TenantInfo;
  }

  /** Empresas ativas para o seletor do login (GET /tenant/directory, sem autenticação; 404 se o diretório estiver desligado). */
  async tenantDirectory(): Promise<TenantInfo[]> {
    const res = await this.raw("GET", "/tenant/directory", undefined, false);
    return (await res.json()) as TenantInfo[];
  }

  /** URL absoluto do logótipo (o servidor devolve caminhos relativos). */
  absolute(path: string) {
    return /^https?:/.test(path) ? path : this.baseUrl + path;
  }

  async login(
    username: string,
    password: string,
    twoFactorCode?: string
  ): Promise<void> {
    const res = await this.raw(
      "POST",
      "/auth/login",
      { username, password, twoFactorCode },
      false
    );
    const t = (await res.json()) as {
      accessToken: string;
      refreshToken: string;
      expiresIn: number;
    };
    await this.tokens.save({
      accessToken: t.accessToken,
      refreshToken: t.refreshToken,
      expiresAt: Date.now() + t.expiresIn * 1000,
    });
  }

  async logout() {
    await this.tokens.save(null);
  }

  me() {
    return this.json<{
      id: string;
      username: string;
      displayName: string;
      roles: string[];
      twoFactorEnabled: boolean;
      tenant: TenantInfo | null;
    }>("GET", "/auth/me");
  }
  registerDevice(d: {
    name: string;
    deviceType: "TABLET" | "POS";
    model?: string;
    serialNo?: string;
    appVersion: string;
  }) {
    return this.json<{
      id: string;
      status: string;
      assignedVesselId: number | null;
    }>("POST", "/api/v1/plt/devices/register", {
      deviceId: this.deviceId,
      ...d,
    });
  }
  deviceStatus() {
    return this.json<{
      id: string;
      status: string;
      assignedVesselId: number | null;
    }>("GET", `/api/v1/plt/devices/${this.deviceId}/status`);
  }

  async push(mutations: Mutation[]) {
    return (
      await this.json<{ results: MutationResult[] }>(
        "POST",
        "/api/v1/sync/push",
        { batchUid: mutations[0]?.mutationUid, mutations }
      )
    ).results;
  }
  pull(since: number, limit = 500) {
    return this.json<PullResponse>(
      "GET",
      `/api/v1/sync/pull?since=${since}&limit=${limit}`
    );
  }
  reference() {
    return this.json<Record<string, unknown>>("GET", "/api/v1/sync/reference");
  }

  private async json<T>(
    method: string,
    path: string,
    body?: unknown
  ): Promise<T> {
    const res = await this.raw(method, path, body, true);
    const text = await res.text();
    return (text ? JSON.parse(text) : {}) as T;
  }

  private async raw(
    method: string,
    path: string,
    body: unknown,
    auth: boolean,
    retry = true
  ): Promise<Response> {
    const headers: Record<string, string> = {
      Accept: "application/json",
      "X-Device-Id": this.deviceId,
      ...this.tenantHeader(),
    };
    if (body !== undefined) headers["Content-Type"] = "application/json";
    if (auth) {
      const t = await this.validTokens();
      if (t) headers.Authorization = `Bearer ${t.accessToken}`;
    }
    let res: Response;
    try {
      res = await this.fetchFn(this.baseUrl + path, {
        method,
        headers,
        body: body === undefined ? undefined : JSON.stringify(body),
      });
    } catch (e) {
      throw new OfflineError(e);
    }
    if (res.status === 401 && auth && retry && (await this.refresh()))
      return this.raw(method, path, body, auth, false);
    if (!res.ok) {
      const p = (await res.json().catch(() => ({}))) as {
        title?: string;
        detail?: string;
        violations?: RuleViolation[];
      };
      throw new ApiError(
        res.status,
        p.title ?? `Erro ${res.status}`,
        p.violations ?? [],
        p.detail
      );
    }
    return res;
  }

  private tenantHeader(): Record<string, string> {
    return this.tenantCode ? { "X-Tenant": this.tenantCode } : {};
  }

  private async validTokens() {
    const t = await this.tokens.load();
    if (t && t.expiresAt - 60_000 < Date.now())
      return (await this.refresh()) ? this.tokens.load() : null;
    return t;
  }

  /** Renova o token de acesso (o refresh token vale a duração máxima da sessão offline, PLTR-002). */
  private async refresh(): Promise<boolean> {
    const t = await this.tokens.load();
    if (!t) return false;
    try {
      const res = await this.fetchFn(this.baseUrl + "/auth/refresh", {
        method: "POST",
        headers: { "Content-Type": "application/json", ...this.tenantHeader() },
        body: JSON.stringify({ refreshToken: t.refreshToken }),
      });
      if (!res.ok) {
        await this.tokens.save(null);
        return false;
      }
      const n = (await res.json()) as {
        accessToken: string;
        refreshToken: string;
        expiresIn: number;
      };
      await this.tokens.save({
        accessToken: n.accessToken,
        refreshToken: n.refreshToken,
        expiresAt: Date.now() + n.expiresIn * 1000,
      });
      return true;
    } catch (e) {
      throw new OfflineError(e);
    }
  }
}
