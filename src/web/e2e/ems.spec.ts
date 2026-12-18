/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, test, type Page } from "@playwright/test";
import { login, shot } from "./auth";

// R3 — EMS no backoffice: despesas com comprovativo, aprovação por níveis e pagamento, registo rápido offline (PWA),
// remunerações (salários com INSS/IRT), distribuição de resultados, relatórios de custos e configuração.
test.describe.configure({ mode: "serial" });

// PNG 1×1 usado como fotografia do talão
const PNG = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==", "base64");
const receipt = { name: "talao.png", mimeType: "image/png", buffer: PNG };
const iso = (d: Date) => d.toISOString().slice(0, 10);
let code = "";

async function logout(page: Page) {
  await page.getByRole("button", { name: "Sair" }).click();
  await expect(page.getByLabel("Utilizador")).toBeVisible();
  await page.context().clearCookies();
}

async function openExpenses(page: Page) {
  await page.goto("/expenses");
  await expect(page.getByRole("heading", { name: "Despesas" })).toBeVisible();
}

test("gestor regista uma despesa com comprovativo e submete-a (EMS-RF-001, EMSR-001)", async ({ page }) => {
  await login(page, "gestor");
  await openExpenses(page);
  await page.getByRole("button", { name: "+ Nova despesa" }).click();
  const dlg = page.getByRole("dialog", { name: "Nova despesa" });
  await dlg.getByLabel("Categoria *").selectOption({ label: "Transportes" });
  await dlg.getByLabel("Descrição *").fill("Táxi para a capitania (E2E)");
  await dlg.getByLabel("Tipo de documento").selectOption("VD");
  await dlg.getByLabel("Número do documento").fill("VD 77/2026");
  await dlg.getByLabel("Valor sem IVA *").fill("12000");
  await expect(dlg.getByText("obrigatório para submeter (EMSR-001)")).toBeVisible();
  await dlg.getByLabel("Comprovativo").setInputFiles(receipt);
  await expect(dlg.getByText("✓ Comprovativo anexado")).toBeVisible();
  await expect(dlg.getByText(/Total 12\s?000,00 Kz/)).toBeVisible();
  await shot(page, "30_new_expense");
  await dlg.getByRole("button", { name: "Gravar e submeter" }).click();
  await expect(page.getByRole("heading", { name: /DP-\d{4}-\d{5}/ })).toBeVisible();
  code = (await page.getByRole("heading", { name: /DP-\d{4}-\d{5}/ }).textContent())!.match(/DP-\d{4}-\d{5}/)![0];
  await expect(page.getByText("Por aprovar", { exact: true })).toBeVisible();
  await expect(page.getByAltText("Comprovativo")).toBeVisible();
  await expect(page.getByRole("button", { name: /Aprovar/ })).toHaveCount(0);          // quem submete não aprova (EMSR-002)
});

test("financeiro aprova; tesouraria paga (EMS-RF-002/003)", async ({ page }) => {
  await login(page, "financeiro");
  await openExpenses(page);
  await expect(page.getByRole("tab", { name: "Por aprovar por mim" })).toHaveAttribute("aria-selected", "true");
  await page.getByRole("cell", { name: new RegExp(code) }).click();
  await expect(page.getByRole("button", { name: "Aprovar (nível 1)" })).toBeVisible();
  await shot(page, "31_expense_to_approve");
  await page.getByRole("button", { name: "Aprovar (nível 1)" }).click();
  await expect(page.getByText("Aprovada — por pagar", { exact: true })).toBeVisible();
  await logout(page);

  await login(page, "tesouraria");
  await openExpenses(page);
  await page.getByRole("tab", { name: "Por pagar" }).click();
  await page.getByRole("cell", { name: new RegExp(code) }).click();
  await page.getByRole("button", { name: "Registar pagamento" }).click();
  const dlg = page.getByRole("dialog", { name: "Registar pagamento" });
  await dlg.getByLabel("Meio").selectOption({ label: "Numerário" });
  await dlg.getByRole("button", { name: /Registar 12/ }).click();
  await expect(page.getByText("Paga", { exact: true })).toBeVisible();
  await shot(page, "32_expense_paid");
});

test("rejeição com motivo devolve a despesa a quem a registou (EMSR-002)", async ({ page }) => {
  await login(page, "financeiro");
  await openExpenses(page);
  await page.getByRole("row", { name: /Rancho/ }).first().click();
  await page.getByRole("button", { name: "Rejeitar" }).click();
  await page.getByLabel("Motivo da rejeição *").fill("Falta o talão do mercado");
  await page.getByRole("dialog", { name: "Rejeitar despesa" }).getByRole("button", { name: "Rejeitar" }).click();
  await expect(page.getByText("Rejeitada", { exact: true })).toBeVisible();
  await expect(page.getByText(/Falta o talão do mercado/).first()).toBeVisible();
});

test("registo rápido no telemóvel sem rede e envio ao voltar a ligação (EMS-RN-001/004)", async ({ page, context }) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await login(page, "gestor");
  await page.goto("/m/despesa");
  await expect(page.getByText("Nova despesa")).toBeVisible();
  await page.getByRole("button", { name: /Gelo/ }).click();
  await page.getByLabel(/Valor pago/).fill("8000");
  await page.getByLabel(/Embarcação/).selectOption({ index: 1 });
  await page.getByLabel("Fotografia do talão").setInputFiles(receipt);
  await expect(page.getByText("✓ Talão fotografado")).toBeVisible();
  await context.setOffline(true);
  await expect(page.getByText("sem rede")).toBeVisible();
  await page.getByRole("button", { name: "Guardar no telemóvel" }).click();
  await expect(page.getByText("Por enviar (1)")).toBeVisible();
  await shot(page, "33_mobile_offline");
  await context.setOffline(false);
  await expect(page.getByText(/1 despesa\(s\) enviada\(s\) para aprovação/)).toBeVisible({ timeout: 15_000 });
  await expect(page.getByText(/Por enviar/)).toHaveCount(0);
  await page.getByRole("link", { name: "Ver as minhas despesas" }).click();
  await page.getByRole("tab", { name: "As minhas" }).click();
  await expect(page.getByRole("cell", { name: /Telemóvel/ }).first()).toBeVisible();
});

test("salários do mês: INSS e IRT, aprovação pela Direção e pagamento (EMS-RF-007)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/payroll");
  await page.getByRole("button", { name: "+ Salários do mês" }).click();
  await page.getByRole("dialog", { name: "Processar salários do mês" }).getByRole("button", { name: "Calcular" }).click();
  const run = page.getByRole("dialog", { name: /Salários mensais · n\.º \d+/ });
  await expect(run.getByText("Rascunho", { exact: true })).toBeVisible();
  await expect(run.getByRole("columnheader", { name: "IRT" })).toBeVisible();
  await expect(run.getByRole("button", { name: "Aprovar", exact: true })).toHaveCount(0);                 // só a Direção aprova
  await shot(page, "34_payroll_draft");
  const title = (await run.getByRole("heading").first().textContent())!;
  await page.keyboard.press("Escape");
  await logout(page);

  await login(page, "direcao");
  await page.goto("/payroll");
  await page.getByRole("row", { name: /Salários mensais/ }).first().click();
  await expect(page.getByRole("dialog", { name: title })).toBeVisible();
  await page.getByRole("button", { name: "Aprovar", exact: true }).click();
  await expect(page.getByRole("dialog").getByText("Aprovado — por pagar", { exact: true })).toBeVisible();
  await expect(page.getByRole("dialog").getByRole("link", { name: "Aprovada — por pagar" }).first()).toBeVisible();
  await page.getByRole("button", { name: "Pagar todos" }).click();
  await page.getByRole("button", { name: /Registar pagamento de/ }).click();
  await expect(page.getByRole("dialog").getByText("Pago", { exact: true })).toBeVisible();
  await shot(page, "35_payroll_paid");
});

test("distribuição de resultados aos sócios: apuramento, aprovação e pagamento (EMS-RF-009, EMSR-008)", async ({ page }) => {
  await login(page, "tesouraria");
  await page.goto("/results");
  await expect(page.getByRole("link", { name: /^P-\d{4}-\d{4}$/ }).first()).toBeVisible();      // rentabilidade por pesca
  await page.getByRole("tab", { name: "Distribuição aos sócios" }).click();
  await page.getByRole("button", { name: "+ Novo apuramento" }).click();
  const dlg = page.getByRole("dialog", { name: "Apuramento de resultados" });
  await dlg.getByLabel("Embarcação *").selectOption({ index: 1 });
  await dlg.getByLabel("Início do período").fill(iso(new Date(Date.now() - 120 * 86_400_000)));
  await dlg.getByLabel("Fim do período").fill(iso(new Date()));
  await dlg.getByRole("button", { name: "Calcular" }).click();
  await expect(dlg.getByText("Receitas (vendas líquidas)")).toBeVisible();
  await expect(dlg.getByRole("columnheader", { name: "Quota" })).toBeVisible();
  await shot(page, "36_distribution_preview");
  await dlg.getByRole("button", { name: "Gravar apuramento" }).click();
  await expect(page.getByRole("dialog", { name: /\d{2}\/\d{2}\/\d{4} – / })).toBeVisible();
  await expect(page.getByRole("button", { name: "Aprovar distribuição" })).toHaveCount(0);   // Financeiro prepara, Direção aprova
  await page.keyboard.press("Escape");
  await logout(page);

  await login(page, "direcao");
  await page.goto("/results");
  await page.getByRole("tab", { name: "Distribuição aos sócios" }).click();
  await page.getByRole("row", { name: /Rascunho/ }).first().click();
  await page.getByRole("button", { name: "Aprovar distribuição" }).click();
  await expect(page.getByRole("dialog").getByText("Aprovado — por pagar", { exact: true })).toBeVisible();
  await shot(page, "37_distribution_approved");
});

test("relatórios de custos, exportação CSV e configuração (EMS-RF-005/011)", async ({ page }) => {
  await login(page, "financeiro");
  await page.goto("/cost-reports");
  await expect(page.getByRole("heading", { name: "Relatórios de custos" })).toBeVisible();
  await expect(page.getByRole("cell", { name: "Combustível e lubrificantes" })).toBeVisible();
  await page.getByLabel("Agrupar por").selectOption("vessel");
  await expect(page.getByRole("columnheader", { name: "Embarcação" })).toBeVisible();
  await shot(page, "38_cost_report");
  const [dl] = await Promise.all([page.waitForEvent("download"), page.getByRole("link", { name: /Exportar CSV/ }).click()]);
  expect(dl.suggestedFilename()).toMatch(/^despesas_\d{8}_\d{8}\.csv$/);

  await page.goto("/ems-config");
  await expect(page.getByRole("cell", { name: "Combustível e lubrificantes" })).toBeVisible();
  await page.getByRole("tab", { name: "Regras de aprovação" }).click();
  await expect(page.getByRole("cell", { name: "Direção" })).toBeVisible();
  await page.getByRole("tab", { name: "Tabela de IRT" }).click();
  await expect(page.getByRole("cell", { name: /150\s?000,00/ }).first()).toBeVisible();
  await shot(page, "39_ems_config");
  await page.goto("/suppliers");
  await expect(page.getByRole("cell", { name: /Fábrica de Gelo/ })).toBeVisible();
});
