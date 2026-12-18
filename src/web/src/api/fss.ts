/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
// FSS (R2): tipos das respostas da API, rótulos e funções puras (cálculo de totais na pré-visualização da venda).
import { keepPreviousData, useQuery } from "@tanstack/react-query";
import { api } from "./client";
import { computeLine } from "../../../domain-ts/src/fss/invoicing.ts";

/** Papéis por operação — espelham as políticas FssRead/FssSell/FssFinance/FssCredit/FssFiscal da API. */
export const FSS_READ = [
  "ADMIN",
  "MANAGEMENT",
  "SALES_OPERATOR",
  "FINANCE",
  "ACCOUNTANT",
];
export const FSS_SELL = ["MANAGEMENT", "SALES_OPERATOR", "FINANCE"];
export const FSS_FINANCE = ["MANAGEMENT", "FINANCE"];
export const FSS_CREDIT = ["MANAGEMENT"];
export const FSS_FISCAL = ["ADMIN", "ACCOUNTANT", "FINANCE"];
/** Quem pode autorizar preço abaixo do mínimo no próprio posto (parâmetro FSS_PRICE_SUPERVISOR_ROLES). */
export const PRICE_SUPERVISORS = ["MANAGEMENT", "FINANCE"];

export const DOC_TYPE: Record<string, string> = {
  FT: "Fatura",
  FR: "Fatura-recibo",
  NC: "Nota de crédito",
  ND: "Nota de débito",
  RC: "Recibo",
};
export const AGT_STATUS: Record<string, { label: string; chip: string }> = {
  PENDING: { label: "Por enviar", chip: "a" },
  SENT: { label: "Enviado", chip: "b" },
  VALID: { label: "Válido", chip: "g" },
  INVALID: { label: "Rejeitado", chip: "r" },
  NOT_REQUIRED: { label: "Não aplicável", chip: "n" },
};
export const LANDING_STATUS: Record<string, { label: string; chip: string }> = {
  OPEN: { label: "Em venda", chip: "g" },
  CLOSED: { label: "Fechado", chip: "b" },
  RECONCILED: { label: "Reconciliado", chip: "n" },
};
export const CASH_STATUS: Record<string, { label: string; chip: string }> = {
  OPEN: { label: "Aberta", chip: "g" },
  CLOSED: { label: "Fechada — por conferir", chip: "a" },
  VERIFIED: { label: "Conferida", chip: "n" },
};
export const MOVEMENT_TYPE: Record<string, string> = {
  CREW_SHARE: "Quinhão da tripulação",
  SUPPORT_BOAT: "Barco de apoio",
  DONATION: "Oferta/doação",
  LOSS: "Perda/deterioração",
  ADJUSTMENT: "Ajuste de inventário",
  SALE: "Venda",
};

export interface Product {
  id: number;
  code: string;
  name: string;
  fishId: number | null;
  fish: string | null;
  presentation: string;
  uomCode: string;
  nominalWeightKg: number | null;
  taxRateId: number;
  taxCode: string;
  taxPercent: number;
  exemptionCode: string | null;
  isActive: boolean;
  rowVersion: number;
  price: {
    uid: string;
    unitPrice: number;
    minUnitPrice: number | null;
    validFrom: string;
    landingUid: string | null;
  } | null;
}
export interface Buyer {
  uid: string;
  code: string;
  fullName: string;
  nickname: string | null;
  taxId: string | null;
  idDocNo: string | null;
  phone: string | null;
  market: string | null;
  status: string;
  isActive: boolean;
  creditAuthorized: boolean;
  creditLimit: number;
  creditTermDays: number;
  openAmount: number;
  overdueAmount: number;
  blockedByOverdue: boolean;
  rowVersion: number;
  availableCredit: number;
}
export interface Landing {
  uid: string;
  code: string;
  status: string;
  landedAt: string;
  vessel: string | null;
  port: string;
  fishingUid: string | null;
  fishingCode: string | null;
  landedBoxes: number;
  soldBoxes: number;
  otherBoxes: number;
  salesTotal: number;
}
export interface DocumentListItem {
  uid: string;
  documentNo: string;
  type: string;
  status: string;
  agtStatus: string;
  date: string;
  at: string;
  customer: string;
  buyerUid: string | null;
  paymentTerms: string;
  dueDate: string | null;
  grossTotal: number;
  contingency: boolean;
  landing: string | null;
  operatorName: string;
}
export interface DocLine {
  uid: string;
  lineNo: number;
  productId: number;
  productCode: string;
  description: string;
  quantity: number;
  uom: string;
  unitPriceBase: number;
  discount: number;
  unitPrice: number;
  netAmount: number;
  taxCode: string;
  taxPercent: number;
  taxAmount: number;
  exemptionCode: string | null;
  priceApprovedBy: string | null;
}
export interface DocumentView {
  document: {
    uid: string;
    documentNo: string;
    type: string;
    status: string;
    agtStatus: string;
    agtRequestId: string | null;
    date: string;
    systemEntryAt: string;
    dueDate: string | null;
    paymentTerms: string;
    buyerUid: string | null;
    buyerCode: string | null;
    customerTaxId: string;
    customerName: string;
    landingUid: string | null;
    landingCode: string | null;
    fishingUid: string | null;
    fishingCode: string | null;
    netTotal: number;
    taxPayable: number;
    grossTotal: number;
    currency: string;
    reference: { uid: string; documentNo: string } | null;
    reason: string | null;
    contingency: boolean;
    chainHash: string | null;
    signature: string | null;
    qr: string | null;
    printCount: number;
    series: string;
    number: number;
    operatorName: string;
    deviceId: string | null;
    lines: DocLine[];
    payments: {
      uid: string;
      method: string;
      methodName: string;
      amount: number;
      reference: string | null;
      status: string;
      allocations: {
        documentUid: string;
        documentNo: string;
        amount: number;
      }[];
    }[];
    creditNotes: {
      uid: string;
      documentNo: string;
      type: string;
      grossTotal: number;
    }[];
    agt: {
      result: string;
      errorCode: string | null;
      errorDesc: string | null;
      requestId: string | null;
      submittedAt: string;
    }[];
    open: number | null;
  };
  issuer: {
    taxId: string;
    name: string;
    address: string;
    software: string;
    validationNo: string;
  };
  shortSignature: string | null;
}
export interface PaymentMethod {
  code: string;
  name: string;
  requiresReference: boolean;
  isCash: boolean;
}

export const useProducts = (landingUid?: string) =>
  useQuery({
    queryKey: ["fss", "products", landingUid ?? ""],
    queryFn: () =>
      api.get<Product[]>(
        `/api/v1/fss/products${landingUid ? `?landingUid=${landingUid}` : ""}`
      ),
    placeholderData: keepPreviousData,
  });
export const useBuyers = () =>
  useQuery({
    queryKey: ["fss", "buyers"],
    queryFn: () => api.get<Buyer[]>("/api/v1/fss/buyers"),
  });
export const useOpenLandings = () =>
  useQuery({
    queryKey: ["fss", "landings", "OPEN"],
    queryFn: () => api.get<Landing[]>("/api/v1/fss/landings?status=OPEN"),
  });
export const usePaymentMethods = () =>
  useQuery({
    queryKey: ["fss", "payment-methods"],
    queryFn: () => api.get<PaymentMethod[]>("/api/v1/fss/payment-methods"),
    staleTime: 10 * 60_000,
  });

// ------------------------------------------------------------------ cálculo (igual ao domínio: IVA por linha, arredondado por excesso ao cêntimo)
export interface DraftLine {
  productId: number;
  quantity: number;
  unitPrice: number;
  taxPercent: number;
  taxCode?: string;
}
/** Totais de uma linha com o mesmo algoritmo do servidor e do POS (domain-ts: base ao cêntimo, IVA arredondado por excesso). */
export function lineTotals(l: DraftLine) {
  if (!(l.quantity > 0)) return { net: 0, tax: 0, gross: 0 };
  const r = computeLine({
    quantity: l.quantity,
    unitPriceBase: Math.round(l.unitPrice * 100),
    discount: 0,
    taxPercent: l.taxPercent,
    taxCode: (l.taxCode ?? "NOR") as "NOR",
  });
  return {
    net: r.netAmount / 100,
    tax: r.taxAmount / 100,
    gross: (r.netAmount + r.taxAmount) / 100,
  };
}
export function draftTotals(lines: DraftLine[]) {
  return lines
    .map(lineTotals)
    .reduce(
      (a, t) => ({
        net: a.net + t.net,
        tax: a.tax + t.tax,
        gross: Math.round((a.gross + t.gross) * 100) / 100,
      }),
      { net: 0, tax: 0, gross: 0 }
    );
}
/** Verdadeiro se o preço praticado estiver abaixo do mínimo (FSSR-006) — exige autorização de supervisor. */
export const belowMinimum = (
  unitPrice: number,
  minUnitPrice: number | null | undefined
) =>
  minUnitPrice !== null &&
  minUnitPrice !== undefined &&
  unitPrice < minUnitPrice;

/** Crédito disponível depois de uma venda (para avisar antes de emitir a fatura). */
export function creditAfter(
  b: Pick<
    Buyer,
    "creditAuthorized" | "status" | "blockedByOverdue" | "availableCredit"
  >,
  gross: number
) {
  if (!b.creditAuthorized)
    return {
      ok: false,
      rule: "FSSR-001",
      message: "Comprador sem crédito autorizado.",
    };
  if (b.status !== "ACTIVE" || b.blockedByOverdue)
    return {
      ok: false,
      rule: "FSSR-003",
      message: "Comprador bloqueado por dívida vencida.",
    };
  if (gross > b.availableCredit)
    return {
      ok: false,
      rule: "FSSR-002",
      message: `Excede o crédito disponível (${b.availableCredit.toFixed(
        2
      )} Kz).`,
    };
  return { ok: true, rule: "", message: "" };
}

export const today = () =>
  new Date(Date.now() + 3_600_000).toISOString().slice(0, 10);
export const daysAgo = (n: number) =>
  new Date(Date.now() + 3_600_000 - n * 86_400_000).toISOString().slice(0, 10);
