/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// Cliente HTTP da API HortoGest. Autenticação por cookie (mesma origem, SameSite=Strict);
// empresa no cabeçalho X-Tenant (ADR-020); erros em Problem Details (RFC 9457) com a lista de regras violadas (ruleId + mensagem).

import { tenantHeaders } from "./tenant";

export interface RuleViolation {
  ruleId: string;
  message: string;
}

export class ApiError extends Error {
  readonly status: number;
  readonly violations: RuleViolation[];
  readonly detail?: string;
  constructor(
    status: number,
    title: string,
    violations: RuleViolation[] = [],
    detail?: string
  ) {
    super(title);
    this.status = status;
    this.violations = violations;
    this.detail = detail;
  }
  has(ruleId: string) {
    return this.violations.some((v) => v.ruleId === ruleId);
  }
}

type Opts = {
  ifMatch?: number | string;
  signal?: AbortSignal;
  contentType?: string;
  accept?: string;
};

let onUnauthorized: (() => void) | undefined;
export const setUnauthorizedHandler = (fn: () => void) => {
  onUnauthorized = fn;
};

export async function request<T>(
  method: string,
  url: string,
  body?: unknown,
  opts: Opts = {}
): Promise<T> {
  const headers: Record<string, string> = {
    Accept: opts.accept ?? "application/json",
    ...tenantHeaders(),
  };

  if (body !== undefined)
    headers["Content-Type"] = opts.contentType ?? "application/json";

  if (opts.ifMatch !== undefined) headers["If-Match"] = `"${opts.ifMatch}"`;

  // corpo em texto quando o tipo não é JSON
  const raw =
    opts.contentType && !opts.contentType.includes("json")
      ? String(body ?? "")
      : undefined;
  const res = await fetch(url, {
    method,
    headers,
    credentials: "same-origin",
    body: body === undefined ? undefined : raw ?? JSON.stringify(body),
    signal: opts.signal,
  });
  const text = await res.text();
  const json = text ? safeParse(text) : undefined;

  if (!res.ok) {
    if (res.status === 401 && !url.startsWith("/auth/login"))
      onUnauthorized?.();
    const p = (json ?? {}) as {
      title?: string;
      detail?: string;
      violations?: RuleViolation[];
    };
    throw new ApiError(
      res.status,
      p.title ?? messageFor(res.status),
      p.violations ?? [],
      p.detail
    );
  }
  return json as T;
}

function safeParse(t: string): unknown {
  try {
    return JSON.parse(t);
  } catch {
    return t;
  }
}

function messageFor(status: number) {
  switch (status) {
    case 403:
      return "Não tem permissão para esta operação.";
    case 404:
      return "Registo não encontrado.";
    case 409:
      return "O registo foi alterado por outra pessoa. Recarregue e tente de novo.";
    default:
      return `Erro ${status}`;
  }
}

export const api = {
  get: <T>(url: string, opts?: Opts) => request<T>("GET", url, undefined, opts),
  post: <T>(url: string, body?: unknown, opts?: Opts) =>
    request<T>("POST", url, body ?? {}, opts),
  put: <T>(url: string, body: unknown, opts?: Opts) =>
    request<T>("PUT", url, body, opts),
  del: <T>(url: string, opts?: Opts) =>
    request<T>("DELETE", url, undefined, opts),
  /** Envia XML (application/xml); a resposta é JSON ou, com accept XML, o texto. */
  xml: <T>(method: string, url: string, xml: string, opts?: Opts) =>
    request<T>(method, url, xml, {
      ...opts,
      contentType: "application/xml; charset=utf-8",
    }),
  text: (url: string) =>
    request<string>("GET", url, undefined, { accept: "application/xml" }),
};

/** Constrói uma query string ignorando valores vazios. */
export function qs(
  params: Record<string, string | number | boolean | undefined | null>
) {
  const p = new URLSearchParams();
  for (const [k, v] of Object.entries(params))
    if (v !== undefined && v !== null && v !== "") p.set(k, String(v));
  const s = p.toString();
  return s ? `?${s}` : "";
}
