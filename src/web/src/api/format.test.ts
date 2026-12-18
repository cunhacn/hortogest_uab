/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, expect, it } from "vitest";
import { toBody, type FieldSpec } from "../components/Form";
import { ApiError, qs, request } from "./client";
import { daysUntil, fmtDateTime, fmtMoney, fmtNum } from "./format";

describe("formatação pt-AO", () => {
  it("datas no fuso de Luanda e números com separadores portugueses", () => {
    expect(fmtDateTime("2026-10-21T04:30:00Z")).toBe("21/10/2026, 05:30");
    expect(fmtNum(1234567.891, 2).replace(/\s/g, " ")).toBe("1 234 567,89");
    expect(fmtMoney(1250000, "AOA").replace(/\s/g, " ")).toBe("1 250 000,00 Kz");
    expect(daysUntil("2026-10-25", new Date(2026, 9, 20, 15))).toBe(5);
  });
});

describe("formulários e cliente HTTP", () => {
  it("converte valores do formulário para o corpo da API", () => {
    const f: FieldSpec[] = [{ key: "n", label: "", type: "number" }, { key: "sel", label: "", type: "select", numeric: true }, { key: "t", label: "" }];
    expect(toBody(f, { n: "12.5", sel: "3", t: "" })).toEqual({ n: 12.5, sel: 3, t: null });
  });
  it("query string ignora vazios", () => expect(qs({ a: 1, b: "", c: undefined, d: "x y" })).toBe("?a=1&d=x+y"));
  it("Problem Details com regras violadas viram ApiError", async () => {
    globalThis.fetch = async () => new Response(JSON.stringify({ title: "Regras", violations: [{ ruleId: "FPL-009", message: "soma 95%" }] }), { status: 422 });
    const e = (await request("PUT", "/x", {}).catch((x: unknown) => x)) as ApiError;
    expect(e).toBeInstanceOf(ApiError);
    expect(e.has("FPL-009")).toBe(true);
    expect(e.status).toBe(422);
  });
});
