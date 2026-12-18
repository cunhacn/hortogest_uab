/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Cliente da API de Gestão de Empresas (/ops): cookie de operador (mesma origem), erros em Problem Details (RFC 9457).
export interface RuleViolation {
  ruleId: string;
  message: string;
}

export class ApiError extends Error {
  constructor(
    readonly status: number,
    title: string,
    readonly violations: RuleViolation[] = [],
    readonly detail?: string
  ) {
    super(title);
  }
  has(ruleId: string) {
    return this.violations.some((v) => v.ruleId === ruleId);
  }
}

export async function request<T>(
  method: string,
  url: string,
  body?: unknown,
  contentType?: string
): Promise<T> {
  const isForm = body instanceof FormData;
  const raw = typeof body === "string" && contentType !== undefined;
  const res = await fetch(url, {
    method,
    credentials: "same-origin",
    headers: {
      Accept: "application/json",
      ...(body !== undefined && !isForm
        ? { "Content-Type": contentType ?? "application/json" }
        : {}),
    },
    body:
      body === undefined
        ? undefined
        : isForm || raw
        ? (body as BodyInit)
        : JSON.stringify(body),
  });
  const text = await res.text();
  const json = text
    ? (() => {
        try {
          return JSON.parse(text);
        } catch {
          return text;
        }
      })()
    : undefined;
  if (!res.ok) {
    const p = (json ?? {}) as {
      title?: string;
      detail?: string;
      violations?: RuleViolation[];
    };
    throw new ApiError(
      res.status,
      p.title ??
        (res.status === 403
          ? "Não tem permissão para esta operação."
          : `Erro ${res.status}`),
      p.violations ?? [],
      p.detail
    );
  }
  return json as T;
}

export const api = {
  get: <T>(u: string) => request<T>("GET", u),
  post: <T>(u: string, b: unknown = {}) => request<T>("POST", u, b),
  put: <T>(u: string, b: unknown) => request<T>("PUT", u, b),
  del: <T>(u: string) => request<T>("DELETE", u),
};

export interface Me {
  id: string;
  username: string;
  role: "OWNER" | "OPERATOR" | "SUPPORT";
  twoFactorEnabled: boolean;
}
export interface TenantRow {
  id: number;
  code: string;
  name: string;
  nif: string | null;
  subdomain: string | null;
  dbName: string;
  status: string;
  statusReason: string | null;
  primaryColor: string | null;
  hasLogo: boolean;
  logoVersion: string | null;
  createdAt: string;
  provisionedAt: string | null;
  users: number;
  admins: number;
  lastAccessAt: string | null;
}
export interface Member {
  userId: string;
  username: string;
  email: string;
  twoFactorEnabled: boolean;
  isAdmin: boolean;
  status: string;
  lastAccessAt: string | null;
  companies: number;
}
export interface TenantDetail
  extends Omit<TenantRow, "users" | "admins" | "lastAccessAt" | "logoVersion"> {
  legalName: string | null;
  logoVersion: number | null;
  members: Member[];
  migrations: { name: string; appliedAt: string }[];
  events: {
    at: string;
    action: string;
    userId: string | null;
    details: string | null;
  }[];
}

export const STATUS: Record<string, [string, string]> = {
  ACTIVE: ["Ativa", "g"],
  SUSPENDED: ["Suspensa", "a"],
  PROVISIONING: ["A aprovisionar", "b"],
  FAILED: ["Falhou", "r"],
  ARCHIVED: ["Arquivada", "n"],
};
export const ROLES: [string, string][] = [
  ["ADMIN", "Administrador"],
  ["MANAGEMENT", "Direção"],
  ["FLEET_MANAGER", "Gestor de frota"],
  ["MASTER", "Mestre"],
  ["SALES_OPERATOR", "Vendas"],
  ["FINANCE", "Financeiro"],
  ["ACCOUNTANT", "Contabilista"],
  ["PARTNER", "Sócio"],
];
export const fmtDate = (s: string | null | undefined) =>
  s
    ? new Date(s).toLocaleString("pt-PT", {
        dateStyle: "short",
        timeStyle: "short",
      })
    : "—";
