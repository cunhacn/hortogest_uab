/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, expect, it } from "vitest";
import { belowMinimum, creditAfter, draftTotals, lineTotals } from "./fss";

describe("FSS — pré-visualização da venda (igual ao servidor)", () => {
  it("2 caixas de carapau a 35 000 Kz com IVA 14 % = 79 800 Kz (vetor do teste de integração)", () => {
    expect(lineTotals({ productId: 1, quantity: 2, unitPrice: 35000, taxPercent: 14 })).toEqual({ net: 70000, tax: 9800, gross: 79800 });
  });
  it("IVA arredondado ao cêntimo por excesso", () => {
    expect(lineTotals({ productId: 1, quantity: 1, unitPrice: 0.07, taxPercent: 14 }).tax).toBe(0.01);
  });
  it("linha isenta não tem IVA", () => {
    expect(lineTotals({ productId: 1, quantity: 3, unitPrice: 100, taxPercent: 14, taxCode: "ISE" }).tax).toBe(0);
  });
  it("quantidade vazia não rebenta a pré-visualização", () => {
    expect(lineTotals({ productId: 1, quantity: 0, unitPrice: 100, taxPercent: 14 }).gross).toBe(0);
  });
  it("totais somam as linhas", () => {
    expect(draftTotals([{ productId: 1, quantity: 2, unitPrice: 35000, taxPercent: 14 }, { productId: 2, quantity: 10, unitPrice: 18000, taxPercent: 14 }]).gross).toBe(79800 + 205200);
  });
  it("FSSR-006: preço abaixo do mínimo", () => {
    expect(belowMinimum(29000, 30000)).toBe(true);
    expect(belowMinimum(30000, 30000)).toBe(false);
    expect(belowMinimum(1, null)).toBe(false);
  });
  it("FSSR-001/002/003: crédito disponível antes de emitir a FT", () => {
    const b = { creditAuthorized: true, status: "ACTIVE", blockedByOverdue: false, availableCredit: 500000 };
    expect(creditAfter(b, 205200).ok).toBe(true);
    expect(creditAfter(b, 518700).rule).toBe("FSSR-002");
    expect(creditAfter({ ...b, creditAuthorized: false }, 1).rule).toBe("FSSR-001");
    expect(creditAfter({ ...b, blockedByOverdue: true }, 1).rule).toBe("FSSR-003");
  });
});
