/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// EMS (R3): tipos, rótulos, compressão de comprovativos (EMS-RN-004) e fila offline do registo rápido no telemóvel (EMS-RN-001).
import { tenantHeaders } from "./tenant";
import { useQuery } from "@tanstack/react-query";
import { api, ApiError } from "./client";

/** Papéis por operação — espelham as políticas EmsRead/EmsRegister/EmsFinance/EmsManagement/EmsConfig da API. */
export const EMS_READ = [
  "ADMIN",
  "MANAGEMENT",
  "FINANCE",
  "ACCOUNTANT",
  "FLEET_MANAGER",
];

export const EMS_REGISTER = [
  "MANAGEMENT",
  "FINANCE",
  "FLEET_MANAGER",
  "MASTER",
  "SALES_OPERATOR",
];

export const EMS_FINANCE = ["MANAGEMENT", "FINANCE"];

export const EMS_MANAGEMENT = ["MANAGEMENT"];

export const EMS_CONFIG = ["ADMIN", "MANAGEMENT", "FINANCE"];

export const EXP_STATUS: Record<string, { label: string; chip: string }> = {
  DRAFT: { label: "Rascunho", chip: "n" },
  SUBMITTED: { label: "Por aprovar", chip: "a" },
  APPROVED: { label: "Aprovada — por pagar", chip: "b" },
  REJECTED: { label: "Rejeitada", chip: "r" },
  PAID: { label: "Paga", chip: "g" },
  CANCELLED: { label: "Anulada", chip: "n" },
};

export const RUN_STATUS: Record<
  string,
  {
    label: string;
    chip: string;
  }
> = {
  DRAFT: { label: "Rascunho", chip: "a" },
  APPROVED: { label: "Aprovado — por pagar", chip: "b" },
  PAID: { label: "Pago", chip: "g" },
  CANCELLED: { label: "Anulado", chip: "n" },
};

export const ORIGIN: Record<string, string> = {
  MANUAL: "Registo",
  MOBILE: "Telemóvel",
  EVENT: "Evento da embarcação",
  LICENSE: "Licença",
  SUPPORT_BOAT: "Barco de apoio",
  RECURRING: "Recorrente",
  PAYROLL: "Remunerações",
};

export const DOC_TYPES: [string, string][] = [
  ["FT", "Fatura"],
  ["FR", "Fatura-recibo"],
  ["VD", "Venda a dinheiro"],
  ["RC", "Recibo"],
  ["NONE", "Sem documento"],
];

export const ROLE_PT: Record<string, string> = {
  FINANCE: "Financeiro",
  MANAGEMENT: "Direção",
  ADMIN: "Administração",
  FLEET_MANAGER: "Gestor de frota",
  ACCOUNTANT: "Contabilista",
};

export interface Lookups {
  categories: {
    id: number;
    code: string;
    name: string;
    requiresVessel: boolean;
    requiresFishing: boolean;
    requiresReceipt: boolean;
    costClass: string;
    pgcAccount: string | null;
  }[];
  costCenters: {
    id: number;
    code: string;
    name: string;
    vesselId: number | null;
  }[];
  suppliers: {
    id: number;
    name: string;
    taxId: string | null;
    defaultCategoryId: number | null;
    paymentTermDays: number;
  }[];
  paymentMethods: {
    code: string;
    name: string;
    requiresReference: boolean;
  }[];
  bankAccounts: {
    id: number;
    iban: string;
    bank: string;
  }[];
  currencies: string[];
  receiptMaxKb: number;
}

export const useEmsLookups = () =>
  useQuery({
    queryKey: ["ems", "lookups"],
    queryFn: () => api.get<Lookups>("/api/v1/ems/lookups"),
    staleTime: 5 * 60_000,
  });

export interface ExpenseListItem {
  uid: string;
  code: string;
  status: string;
  date: string;
  description: string;
  category: string;
  costCenter: string;
  vessel: string | null;
  fishingCode: string | null;
  supplier: string | null;
  grossAmount: number;
  currency: string;
  amountAoa: number;
  dueDate: string | null;
  origin: string;
  hasReceipt: boolean;
  paid: number;
  levelDone: number;
  costClass: string;
}

export interface ExpenseView {
  expense: {
    uid: string;
    code: string;
    status: string;
    origin: string;
    categoryId: number;
    category: string;
    categoryCode: string;
    pgcAccount: string | null;
    costCenterId: number;
    costCenter: string;
    vesselId: number | null;
    vessel: string | null;
    fishingUid: string | null;
    fishingCode: string | null;
    eventUid: string | null;
    eventDescription: string | null;
    certificateId: number | null;
    certificate: string | null;
    supplierId: number | null;
    supplier: string | null;
    supplierDocType: string;
    supplierDocNo: string | null;
    supplierTaxId: string | null;
    expenseDate: string;
    description: string;
    quantity: number | null;
    uomCode: string | null;
    netAmount: number;
    taxAmount: number;
    grossAmount: number;
    currency: string;
    exchangeRate: number;
    amountAoa: number;
    costClass: string;
    dueDate: string | null;
    receiptUid: string | null;
    receiptMime: string | null;
    submittedBy: string | null;
    submittedById: string | null;
    submittedAt: string | null;
    approvedBy: string | null;
    approvedAt: string | null;
    rejectionReason: string | null;
    agtValidation: string | null;
    agtValidatedAt: string | null;
    deductibleTaxPct: number | null;
    remarks: string | null;
    round: number;
    levelDone: number;
    createdBy: string | null;
    rowVersion: number;
    approvals: {
      round: number;
      level: number;
      role: string;
      decision: string;
      user: string;
      at: string;
      comment: string | null;
    }[];
    payments: {
      uid: string;
      paidAt: string;
      amount: number;
      method: string;
      reference: string | null;
      account: string | null;
      paidBy: string | null;
    }[];
    payroll: {
      runId: number;
    } | null;
  };
  levels: {
    level: number;
    role: string;
  }[];
  nextLevel: {
    level: number;
    role: string;
  } | null;
  canDecide: boolean;
  paid: number;
  open: number;
  costAoa: number | null;
  deductibleVatAoa: number | null;
}

// ------------------------------------------------------------------ comprovativos: compressão no dispositivo (≤ 300 KB, JPEG) — EMS-RN-004
/** Dimensões de destino mantendo a proporção (lado maior ≤ max). */
export function fitWithin(w: number, h: number, max: number) {
  if (w <= max && h <= max) return { w, h };
  const k = max / Math.max(w, h);
  return {
    w: Math.round(w * k),
    h: Math.round(h * k),
  };
}

/** Comprime uma fotografia para JPEG até caber em maxKb (reduz a qualidade e, se preciso, as dimensões). PDFs passam sem alteração. */
export async function compressImage(file: File, maxKb = 300): Promise<Blob> {
  if (!file.type.startsWith("image/")) return file;

  if (file.size <= maxKb * 1024 && file.type === "image/jpeg") return file;

  const bmp = await createImageBitmap(file);
  let side = 1600;
  for (let attempt = 0; attempt < 6; attempt++) {
    const { w, h } = fitWithin(bmp.width, bmp.height, side);
    const canvas = document.createElement("canvas");
    canvas.width = w;
    canvas.height = h;
    canvas.getContext("2d")!.drawImage(bmp, 0, 0, w, h);

    for (const q of [0.8, 0.65, 0.5]) {
      const blob = await new Promise<Blob | null>((r) =>
        canvas.toBlob(r, "image/jpeg", q)
      );
      if (blob && blob.size <= maxKb * 1024) return blob;
    }
    side = Math.round(side * 0.75);
  }
  throw new Error(`Não foi possível reduzir a fotografia a ${maxKb} KB.`);
}

export async function uploadReceipt(
  blob: Blob,
  name = "comprovativo.jpg"
): Promise<string> {
  const form = new FormData();

  form.append("file", blob, name);
  form.append("category", "RECEIPT");

  const res = await fetch("/api/v1/plt/attachments", {
    method: "POST",
    body: form,
    credentials: "same-origin",
    headers: tenantHeaders(),
  });

  const json = await res.json().catch(() => ({}));
  if (!res.ok)
    throw new ApiError(
      res.status,
      json.title ?? `Erro ${res.status}`,
      json.violations ?? []
    );

  return json.uid as string;
}

// ------------------------------------------------------------------ fila offline do registo rápido (PWA) — o UID gerado no telemóvel torna o envio idempotente
export interface QueuedExpense {
  uid: string;
  body: Record<string, unknown>;
  receipt?: string;
  submit: boolean;
  queuedAt: string;
  error?: string;
}

const QKEY = "hg.ems.queue";

export interface KV {
  getItem(k: string): string | null;
  setItem(k: string, v: string): void;
}

const store = (): KV | null => {
  try {
    return typeof localStorage === "undefined" ? null : localStorage;
  } catch {
    return null;
  }
};

export function readQueue(kv: KV | null = store()): QueuedExpense[] {
  try {
    return JSON.parse(kv?.getItem(QKEY) ?? "[]") as QueuedExpense[];
  } catch {
    return [];
  }
}

export function writeQueue(q: QueuedExpense[], kv: KV | null = store()) {
  try {
    kv?.setItem(QKEY, JSON.stringify(q));
  } catch {
    /* sem armazenamento: só em memória */
  }
}

export function enqueue(e: QueuedExpense, kv: KV | null = store()) {
  writeQueue([...readQueue(kv).filter((x) => x.uid !== e.uid), e], kv);
}

export const dataUrlToBlob = (u: string) => {
  const [head, b64] = u.split(",");
  const bytes = Uint8Array.from(atob(b64), (c) => c.charCodeAt(0));
  return new Blob([bytes], {
    type: /data:([^;]+)/.exec(head)?.[1] ?? "application/octet-stream",
  });
};

export const blobToDataUrl = (b: Blob) =>
  new Promise<string>((ok, ko) => {
    const r = new FileReader();
    r.onload = () => ok(String(r.result));
    r.onerror = ko;
    r.readAsDataURL(b);
  });

export interface Sender {
  upload(blob: Blob): Promise<string>;
  create(body: Record<string, unknown>): Promise<unknown>;
  submit(uid: string): Promise<unknown>;
}
const http: Sender = {
  upload: (b) => uploadReceipt(b),
  create: (body) => api.post("/api/v1/ems/expenses", body),
  submit: (uid) => api.post(`/api/v1/ems/expenses/${uid}/submit`),
};

/**
 * Envia a fila pela ordem: comprovativo → despesa (UID do telemóvel, idempotente) → submissão.
 * Erros de rede deixam o item na fila; erros de regra (4xx) ficam registados no item para o utilizador corrigir na web.
 */
export async function flushQueue(
  send: Sender = http,
  kv: KV | null = store()
): Promise<{ sent: number; failed: number; left: number; drafts: string[] }> {
  let sent = 0,
    failed = 0;
  const drafts: string[] = [];
  for (const item of readQueue(kv)) {
    let stage: "upload" | "create" | "submit" = "upload";
    try {
      const body: Record<string, unknown> = { ...item.body, uid: item.uid };
      if (item.receipt && !body.receiptUid) {
        body.receiptUid = await send.upload(dataUrlToBlob(item.receipt));
        writeQueue(
          readQueue(kv).map((x) =>
            x.uid === item.uid
              ? { ...x, body: { ...x.body, receiptUid: body.receiptUid } }
              : x
          ),
          kv
        );
      }
      stage = "create";
      await send.create(body);
      stage = "submit";
      if (item.submit) await send.submit(item.uid);
      writeQueue(
        readQueue(kv).filter((x) => x.uid !== item.uid),
        kv
      );
      sent++;
    } catch (e) {
      if (!(e instanceof ApiError)) break; // sem rede: tenta mais tarde, mantendo a ordem
      failed++;
      const msg = e.violations.length
        ? e.violations.map((v) => `${v.ruleId}: ${v.message}`).join(" ")
        : e.message;
      if (stage === "submit") {
        // a despesa ficou criada em rascunho; a submissão é corrigida na web
        writeQueue(
          readQueue(kv).filter((x) => x.uid !== item.uid),
          kv
        );
        drafts.push(`${item.body.description ?? item.uid}: ${msg}`);
      } else
        writeQueue(
          readQueue(kv).map((x) =>
            x.uid === item.uid ? { ...x, error: msg } : x
          ),
          kv
        );
    }
  }
  return { sent, failed, left: readQueue(kv).length, drafts };
}
