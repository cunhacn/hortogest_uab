/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { describe, expect, it } from "vitest";
import { buildCrumbs, type MenuEntry } from "./Crumbs";

const menu: MenuEntry[] = [
  { to: "/", label: "Painel", section: "Principal" }, { to: "/fleet", label: "Frota", section: "Principal" }, { to: "/fishing", label: "Pescas", section: "Principal" },
  { to: "/sales", label: "Vendas", section: "Comercial" }, { to: "/expenses", label: "Despesas", section: "Financeiro" }, { to: "/admin", label: "Administração", section: "Sistema" },
];
const show = (p: string, l: string | null = null) => buildCrumbs(p, menu, l).map((c) => (c.to ? `${c.label}→${c.to}` : c.label));

describe("Caminho de navegação (breadcrumbs)", () => {
  it("telas do menu: secção e item", () => {
    expect(show("/")).toEqual(["Painel"]);
    expect(show("/fleet")).toEqual(["Painel→/", "Principal", "Frota"]);
    expect(show("/admin")).toEqual(["Painel→/", "Sistema", "Administração"]);
  });
  it("detalhes ligam de volta à lista e ao registo", () => {
    expect(show("/fleet/2", "Hortomar II")).toEqual(["Painel→/", "Principal", "Frota→/fleet", "Hortomar II"]);
    expect(show("/fishing/abc/edit", "P-2026-0047")).toEqual(["Painel→/", "Principal", "Pescas→/fishing", "P-2026-0047→/fishing/abc", "Editar"]);
    expect(show("/fishing/new")).toEqual(["Painel→/", "Principal", "Pescas→/fishing", "Planear pesca"]);
    expect(show("/sales/u1", "FT HG2026/12")).toEqual(["Painel→/", "Comercial", "Vendas→/sales", "FT HG2026/12"]);
    expect(show("/expenses/e1", "DP-2026-00007")).toEqual(["Painel→/", "Financeiro", "Despesas→/expenses", "DP-2026-00007"]);
  });
});
