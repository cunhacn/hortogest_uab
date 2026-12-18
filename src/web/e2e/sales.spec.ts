/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, test, type Page } from "@playwright/test";
import { login, shot } from "./auth";

// R2 — FSS no backoffice: vendas, crédito, recebimentos, retificação, lotes, AGT, SAF-T e relatórios.
test.describe.configure({ mode: "serial" });
test.beforeEach(async ({ page }) => { await page.addInitScript(() => { window.print = () => { (window as unknown as { printed: number }).printed = 1; }; }); });

const money = (s: string) => new RegExp(s.replace(/ /g, "\\s?"));
async function newSale(page: Page) {
  await page.goto("/sales");
  await page.getByRole("button", { name: "+ Nova venda" }).click();
  await expect(page.getByRole("dialog", { name: "Nova venda" })).toBeVisible();
}

test("vendas: indicadores e documentos de demonstração", async ({ page }) => {
  await login(page, "vendedora");
  await page.goto("/sales");
  await expect(page.getByRole("heading", { name: "Vendas" })).toBeVisible();
  await expect(page.getByText("Em dívida")).toBeVisible();
  await expect(page.getByRole("cell", { name: /FT HGSEDEFT\d{4}\/1/ })).toBeVisible();
  await expect(page.getByRole("cell", { name: /RC HGSEDERC\d{4}\/1/ })).toBeVisible();
  await shot(page, "20_sales");
  await expect(page.getByRole("link", { name: /Fiscal/ })).toHaveCount(0);           // FssFiscal: só Admin, Contabilista, Financeiro
});

test("venda a pronto: FR numerada, assinada, com QR AGT (FSS-RF-003, FSSR-004/005)", async ({ page }) => {
  await login(page, "vendedora");
  await newSale(page);
  await page.getByLabel("Produto da linha 1").selectOption({ label: "Carapau fresco — caixa" });
  await page.getByLabel("Caixas da linha 1").fill("2");
  await expect(page.getByText(money("Total 79 800,00 Kz"))).toBeVisible();           // 2 × 35 000 + IVA 14 %
  await shot(page, "21_new_sale");
  await page.getByRole("button", { name: /Emitir FR/ }).click();
  await expect(page.getByRole("heading", { name: /FR HGSEDEFR\d{4}\/\d+/ })).toBeVisible();
  const inv = page.getByTestId("invoice");
  await expect(inv.getByText("Fatura-recibo", { exact: true })).toBeVisible();
  await expect(inv.getByText("Consumidor final", { exact: true })).toBeVisible();
  await expect(inv.getByText(money("79 800,00")).first()).toBeVisible();
  await expect(inv.getByAltText("Código QR AGT")).toBeVisible();
  await expect(inv.getByText(/Processado por programa validado/)).toBeVisible();
  await page.getByRole("button", { name: /Imprimir/ }).click();
  await expect(inv.getByText("Original")).toBeVisible();
  await expect.poll(() => page.evaluate(() => (window as unknown as { printed?: number }).printed)).toBe(1);
  await shot(page, "22_invoice_a4");
  // na impressão sai só o documento: sem o número/emissor/local no topo da página nem os blocos laterais
  await page.emulateMedia({ media: "print" });
  await expect(page.getByRole("heading", { name: /FR HGSEDEFR\d{4}\/\d+/ })).toBeHidden();
  await expect(page.getByText(/emitido por .* no backoffice/)).toBeHidden();
  await expect(page.getByRole("heading", { name: "Documento", exact: true })).toBeHidden();
  await expect(inv).toBeVisible();
  await shot(page, "22b_invoice_print");
  await page.emulateMedia({ media: "screen" });
});

test("preço abaixo do mínimo exige PIN de supervisor (FSSR-006)", async ({ page }) => {
  await login(page, "vendedora");
  await newSale(page);
  await page.getByLabel("Produto da linha 1").selectOption({ label: "Carapau fresco — caixa" });
  await page.getByLabel("Preço da linha 1").fill("29000");
  await expect(page.getByText("FSSR-006 — preço abaixo do mínimo: autorização do supervisor")).toBeVisible();
  await page.getByLabel("Supervisor (utilizador)").fill("direcao");
  await page.getByLabel("PIN do supervisor").fill("0000");
  await page.getByRole("button", { name: /Emitir FR/ }).click();
  await expect(page.getByText(/FSSR-006/).last()).toBeVisible();
  await page.getByLabel("PIN do supervisor").fill("1357");
  await shot(page, "23_supervisor_pin");
  await page.getByRole("button", { name: /Emitir FR/ }).click();
  await expect(page.getByRole("heading", { name: /FR HGSEDEFR/ })).toBeVisible();
});

test("venda a crédito respeita o limite (FSSR-002) e vence no prazo do comprador", async ({ page }) => {
  await login(page, "vendedora");
  await newSale(page);
  await page.getByRole("dialog").getByLabel("Documento", { exact: true }).selectOption("FT");
  await page.getByLabel("Comprador *").selectOption({ label: "C0003 · Rosa Cassule" });
  await page.getByLabel("Produto da linha 1").selectOption({ label: "Carapau fresco — caixa" });
  await page.getByLabel("Caixas da linha 1").fill("13");
  await expect(page.getByText(/FSSR-002: Excede o crédito disponível/)).toBeVisible();
  await expect(page.getByRole("button", { name: /Emitir FT/ })).toBeDisabled();
  await page.getByLabel("Caixas da linha 1").fill("5");
  await page.getByRole("button", { name: /Emitir FT/ }).click();
  await expect(page.getByRole("heading", { name: /FT HGSEDEFT/ })).toBeVisible();
  await expect(page.getByTestId("invoice").getByText(/Vencimento/)).toBeVisible();
});

test("comprador: conta corrente e recebimento com recibo FIFO (FSS-RF-006, FSSR-009)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/buyers");
  await page.getByRole("cell", { name: /Maria José Kiala/ }).click();
  await expect(page.getByRole("heading", { name: /Maria José Kiala/ })).toBeVisible();
  await expect(page.getByText("Antiguidade da dívida")).toBeVisible();
  await shot(page, "24_buyer");
  await page.getByRole("tab", { name: "Conta corrente" }).click();
  await expect(page.getByRole("cell", { name: /RC HGSEDERC/ })).toBeVisible();
  await page.getByRole("button", { name: "Receber pagamento" }).click();
  await page.getByLabel("Montante recebido (Kz)").fill("50000");
  await page.getByLabel("Meio de pagamento").selectOption({ label: "Transferência bancária" });
  await page.getByRole("button", { name: /Emitir recibo/ }).click();
  await expect(page.getByRole("alert")).toBeVisible();                                     // TB exige referência
  await page.getByLabel(/Referência/).fill("TRF-E2E-1");
  await page.getByRole("button", { name: /Emitir recibo/ }).click();
  await expect(page.getByRole("heading", { name: /RC HGSEDERC\d{4}\/\d+/ })).toBeVisible();
  await expect(page.getByTestId("invoice").getByText("Documento liquidado")).toBeVisible();
  await shot(page, "25_receipt");
});

test("nota de crédito parcial e anulação (FSSR-008, FSS-RF-012)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/sales");
  await page.getByLabel("Tipo de documento").selectOption("FT");
  await page.getByRole("cell", { name: /FT HGSEDEFT\d{4}\/2/ }).click();
  await page.getByRole("button", { name: "Nota de crédito" }).click();
  await page.getByLabel(/Quantidade a creditar de/).first().fill("1");
  await page.getByLabel("Motivo *").fill("Uma caixa devolvida por falta de qualidade");
  await page.getByRole("button", { name: /Emitir NC/ }).click();
  await expect(page.getByText(/NC HGSEDENC\d{4}\/1 emitida/)).toBeVisible();
  await expect(page.getByRole("link", { name: /NC HGSEDENC/ })).toBeVisible();
  await page.getByRole("link", { name: /NC HGSEDENC/ }).click();
  await expect(page.getByTestId("invoice").getByText("Nota de crédito")).toBeVisible();
  await page.getByRole("button", { name: "Anular" }).click();
  await page.getByLabel("Motivo *").fill("Retificação emitida por engano");
  await page.getByRole("button", { name: "Anular documento" }).click();
  await expect(page.getByTestId("invoice").getByText("ANULADO")).toBeVisible();
  await shot(page, "26_cancelled_nc");
});

test("desembarque: balanço do lote e saídas com motivo (FSS-RF-008, FSSR-007)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/landings");
  await page.getByRole("cell", { name: /D-\d{4}-0001/ }).click();
  await expect(page.getByTestId("landing-balance").getByText("Carapau fresco — caixa")).toBeVisible();
  await expect(page.getByText("Estimativa de bordo")).toBeVisible();
  await page.getByRole("button", { name: /Saída/ }).click();
  await page.getByLabel("Tipo").selectOption("LOSS");
  await page.getByLabel("Caixas").fill("1");
  await page.getByRole("button", { name: "Registar" }).click();
  await expect(page.getByText(/FSSR-007/)).toBeVisible();
  await page.getByLabel("Motivo *").fill("Caixa partida na descarga");
  await page.getByRole("button", { name: "Registar" }).click();
  await expect(page.getByText("Perda/deterioração")).toBeVisible();
  await page.getByRole("button", { name: "Reconciliar com a pesca" }).click();
  await expect(page.getByText(/caixa\(s\) por vender ou justificar/)).toBeVisible();
  await page.keyboard.press("Escape");
  // FSSR-014: com caixas por vender o lote não fecha
  await expect(page.getByText(/toda a produção tem de estar vendida ou abatida/)).toBeVisible();
  await expect(page.getByRole("button", { name: "Fechar lote" })).toBeDisabled();
  await shot(page, "27_landing");
});

test("lote: fechar só com tudo vendido ou abatido e reabrir com motivo (FSSR-014/015)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/landings");
  await page.getByRole("button", { name: "+ Registar desembarque" }).click();
  const dlg = page.getByRole("dialog", { name: "Registar desembarque" });
  await dlg.getByLabel("Porto *").selectOption({ index: 1 });
  await dlg.getByLabel("Caixas de Sardinha fresca — caixa").fill("3");
  await dlg.getByRole("button", { name: "Criar lote" }).click();
  await expect(page.getByRole("heading", { name: /Lote D-\d{4}-\d{4}/ })).toBeVisible();
  await expect(page.getByRole("button", { name: "Fechar lote" })).toBeDisabled();
  await page.getByRole("button", { name: /Saída/ }).click();
  await page.getByLabel("Tipo").selectOption("DONATION");
  await page.getByLabel("Caixas").fill("3");
  await page.getByRole("button", { name: "Registar" }).click();
  await expect(page.getByRole("button", { name: "Fechar lote" })).toBeEnabled();
  await page.getByRole("button", { name: "Fechar lote" }).click();
  await expect(page.getByText("Fechado", { exact: true })).toBeVisible();
  await expect(page.getByRole("button", { name: /Saída/ })).toHaveCount(0);
  await page.getByRole("button", { name: "Reabrir lote" }).click();
  await page.getByLabel("Motivo *").fill("Doação lançada no lote errado");
  await page.getByRole("dialog").getByRole("button", { name: "Reabrir" }).click();
  await expect(page.getByText("Em venda", { exact: true })).toBeVisible();
  await expect(page.getByText(/reaberto \(fechado\) por Rita Neto/)).toBeVisible();
});

test("fiscal: envio à AGT (simulador) e SAF-T (FSS-RF-011/015)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/fiscal");
  await expect(page.getByText(/Modo simulador/)).toBeVisible();
  await page.getByRole("button", { name: "Enviar agora" }).click();
  await expect(page.getByText(/documento\(s\) enviados/)).toBeVisible();
  await page.getByRole("button", { name: "Enviar agora" }).click();                 // consulta de estado
  await expect(page.locator(".kpi").filter({ hasText: "Válido" }).locator(".val")).not.toHaveText("0");
  await shot(page, "28_agt");
  await page.getByRole("tab", { name: "Séries" }).click();
  await expect(page.getByRole("cell", { name: /HGSEDEFT\d{4}/ })).toBeVisible();
  await page.getByRole("tab", { name: "SAF-T (AO)" }).click();
  const [download] = await Promise.all([page.waitForEvent("download"), page.getByRole("link", { name: /Gerar ficheiro XML/ }).click()]);
  expect(download.suggestedFilename()).toMatch(/SAFT.*\.xml$/i);
});

test("relatórios: vendas por comprador e antiguidade de saldos (FSS-RF-007)", async ({ page }) => {
  await login(page, "direcao");
  await page.goto("/sales-reports");
  await page.getByLabel("Agrupar por").selectOption("buyer");
  await expect(page.getByTestId("sales-report").getByText("Maria José Kiala")).toBeVisible();
  await page.getByRole("tab", { name: "Antiguidade de saldos" }).click();
  await expect(page.getByText(/C0001/)).toBeVisible();
  await shot(page, "29_reports");
});

test("Direção: crédito exige identificação (FSSR-012) e PIN de supervisor do POS", async ({ page }) => {
  await login(page, "direcao");
  await page.goto("/buyers");
  await page.getByRole("cell", { name: /Joana Manuel/ }).click();
  await page.getByRole("button", { name: "Crédito…" }).click();
  await expect(page.getByText(/FSSR-012/)).toBeVisible();
  await page.getByLabel("Limite (Kz)").fill("100000");
  await page.getByRole("button", { name: "Gravar" }).click();
  await expect(page.getByRole("alert")).toContainText("FSSR-012");
  await page.getByRole("button", { name: "Cancelar" }).click();
  await page.getByRole("button", { name: "PIN POS" }).click();
  await page.getByLabel("Novo PIN (4 a 8 dígitos)").fill("2468");
  await page.getByLabel("Confirmar PIN").fill("2468");
  await page.getByRole("button", { name: "Gravar PIN" }).click();
  await expect(page.getByText("PIN do POS gravado.")).toBeVisible();
});
