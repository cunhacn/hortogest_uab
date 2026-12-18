/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, test } from "@playwright/test";
import { login, shot } from "./auth";

test.describe.configure({ mode: "serial" });

test("painel mostra a frota e as próximas pescas", async ({ page }) => {
  await login(page, "gestor");
  await expect(page.getByRole("heading", { name: "Painel" })).toBeVisible();
  await expect(page.getByText("Hortomar II").first()).toBeVisible();
  await expect(page.getByText("Em manutenção").first()).toBeVisible();
  await expect(page.getByText(/P-\d{4}-0047/)).toBeVisible();
  await shot(page, "03_dashboard");
});

test("ficha da embarcação e quotas dos sócios (FPL-009)", async ({ page }) => {
  await login(page, "direcao");
  await page.goto("/fleet");
  await shot(page, "04_fleet");
  await page.getByText("Hortomar I", { exact: true }).click();
  await expect(page.getByRole("heading", { name: /Hortomar I/ })).toBeVisible();
  await page.getByRole("tab", { name: "Sócios e quotas" }).click();
  await expect(page.getByTestId("share-total")).toContainText("100,0000 %");
  await page.getByLabel("Quota de Beatriz Kiala").fill("30");
  await expect(page.getByTestId("share-total")).toContainText("95,0000 %");
  await expect(page.getByRole("button", { name: "Gravar alterações" })).toBeDisabled();
  await page.getByLabel("Quota de António Mendes").fill("55");
  await expect(page.getByTestId("share-total")).toContainText("100,0000 %");
  await shot(page, "05_vessel_partners");
  await page.getByRole("button", { name: "Gravar alterações" }).click();
  await expect(page.getByText("Quotas gravadas.")).toBeVisible();
  await expect(page.getByText(/António Mendes: 50,00 % → 55,00 %/)).toBeVisible();
  await page.getByRole("tab", { name: "Licenças e certificados" }).click();
  await expect(page.getByText("A renovar").first()).toBeVisible();
  await page.getByRole("tab", { name: "Eventos" }).click();
  await expect(page.getByText("Manutenção preventiva anual (docagem)")).toBeVisible();
});

test("planear pesca com verificação de regras e escala (FPL-002/012)", async ({ page }) => {
  await login(page, "gestor");
  await page.goto("/fishing/new");
  await expect(page.getByRole("heading", { name: "Planear pesca" })).toBeVisible();
  const d = new Date(); d.setDate(d.getDate() + 9);
  const day = d.toISOString().slice(0, 10);
  await page.getByLabel("Partida planeada").fill(`${day}T04:30`);
  await page.getByLabel("Regresso planeado").fill(`${day}T18:00`);
  await page.getByLabel("Zona de pesca").selectOption({ label: "Cacuaco Norte · 14 NM" });
  await page.getByLabel("Mestre").selectOption({ label: "Carlos Mbinda" });
  await expect(page.getByTestId("rule-FPL-002")).toContainText("Embarcação num estado que permite pescar");
  for (const n of ["Manuel Tchipa", "Pedro Cangombe", "Abel Cassoma", "João Sapalo", "Filipe Dala", "Mário Jamba", "Nuno Kalunga", "Luís Manuel"])
    await page.getByLabel(`Escalar ${n}`).check();
  await expect(page.getByText("FPL-012").first()).toBeVisible();          // Luís Manuel está de férias
  await shot(page, "06_plan_fishing");
  await expect(page.getByRole("button", { name: "Guardar pesca planeada" })).toBeDisabled();
  await page.getByLabel("Escalar Luís Manuel").uncheck();
  await expect(page.getByText("Escala sem conflitos")).toBeVisible();
  await page.getByRole("button", { name: "Guardar pesca planeada" }).click();
  await expect(page.getByText("Pesca planeada.")).toBeVisible();
  await expect(page.getByRole("heading", { name: /P-\d{4}-\d{4}/ })).toBeVisible();
  await expect(page.getByText("Carlos Mbinda").first()).toBeVisible();
  await shot(page, "07_fishing_detail_planned");

  // vessel 2 em manutenção → regra FPL-002 falha
  await page.goto("/fishing/new");
  await page.getByLabel("Embarcação").selectOption({ label: "Hortomar II · Em manutenção" });
  await expect(page.getByTestId("rule-FPL-002")).toContainText("não está num estado");
});

test("relatório de uma pesca concluída e calendário", async ({ page }) => {
  await login(page, "gestor");
  await page.goto("/fishing");
  // vista mensal (por omissão): mês completo de segunda a domingo, sem dias repetidos
  const month = page.getByTestId("month-calendar");
  await expect(month).toBeVisible();
  await expect(month.locator(".ev.MAINT").first()).toBeVisible();
  const nums = await month.locator(".day:not(.out) .dn").allTextContents();
  expect(nums.map(Number)).toEqual(Array.from({ length: nums.length }, (_, i) => i + 1));
  await shot(page, "08_calendar");
  // filtro por embarcação e vista de duas semanas
  await page.getByLabel("Embarcação").selectOption({ label: "Hortomar II" });
  await expect(month.locator(".ev.MAINT").first()).toContainText("Reparação");
  await page.getByRole("button", { name: "2 semanas" }).click();
  await expect(page.locator(".cal .vs")).toHaveText(["Hortomar II"]);
  await page.getByLabel("Embarcação").selectOption({ label: "Todas as embarcações" });
  await expect(page.locator(".cal .vs").first()).toBeVisible();
  await shot(page, "08b_calendar_weeks");
  await page.getByRole("tab", { name: "Lista" }).click();
  await page.getByLabel("Filtrar por estado").selectOption("COMPLETED");
  await page.getByText(/P-\d{4}-0046/).click();
  await expect(page.getByText("Produção nos porões (estimativa)")).toBeVisible();
  await expect(page.getByRole("img", { name: "Percurso da embarcação" })).toBeVisible();
  await shot(page, "09_fishing_report");
});

test("administração: utilizadores, dispositivos e parâmetros", async ({ page }) => {
  await login(page, "admin");
  await page.goto("/admin");
  await expect(page.getByText("José Kiala (Mestre)")).toBeVisible();
  await shot(page, "10_admin_users");
  await page.getByRole("tab", { name: "Dispositivos" }).click();
  await expect(page.getByText("Tablet Hortomar I")).toBeVisible();
  await page.getByRole("tab", { name: "Parâmetros" }).click();
  await page.getByText("FPS_MIN_CREW").click();
  await page.getByLabel(/Valor \(INT\)/).fill("abc");
  await page.getByRole("button", { name: "Gravar" }).click();
  await expect(page.getByText(/PLT-RF-005/)).toBeVisible();
  await page.getByLabel(/Valor \(INT\)/).fill("8");
  await page.getByRole("button", { name: "Gravar" }).click();
  await page.getByRole("tab", { name: "Auditoria" }).click();
  await expect(page.getByRole("cell", { name: "ENABLE_2FA" }).first()).toBeVisible();
  await shot(page, "11_admin_audit");
});

test("o gestor de frota não vê a administração", async ({ page }) => {
  await login(page, "gestor");
  await expect(page.getByRole("link", { name: /Administração/ })).toHaveCount(0);
});

test("menu recolhível e caminho com ligações para voltar (PLT-RN-006)", async ({ page }) => {
  await login(page, "gestor");
  // caminho: lista → detalhe → voltar pela ligação do caminho e pelo botão «Voltar»
  await page.locator(".side").getByRole("link", { name: "Frota" }).click();
  await page.getByText("Hortomar I", { exact: true }).click();
  const crumb = page.getByRole("navigation", { name: "Caminho" });
  await expect(crumb).toContainText("Hortomar I");
  await crumb.getByRole("link", { name: "Frota" }).click();
  await expect(page).toHaveURL(/\/fleet$/);
  await page.getByRole("button", { name: "Voltar à página anterior" }).click();
  await expect(page).toHaveURL(/\/fleet\/\d+$/);
  await page.goto("/fishing/new");                                         // registo novo: o caminho liga à lista «Pescas»
  await expect(page.getByRole("navigation", { name: "Caminho" }).getByRole("link", { name: "Pescas" })).toBeVisible();
  // menu recolhido: só ícones, memorizado no navegador
  await page.getByRole("button", { name: "Recolher o menu" }).click();
  await expect(page.locator(".app")).toHaveClass(/collapsed/);
  await shot(page, "12_menu_collapsed");
  await page.reload();
  await expect(page.locator(".app")).toHaveClass(/collapsed/);
  await page.locator(".side").getByRole("link", { name: "Pessoal" }).click();
  await expect(page).toHaveURL(/\/staff$/);
  await page.getByRole("button", { name: "Expandir o menu" }).click();
  await expect(page.locator(".app")).not.toHaveClass(/collapsed/);
  // telemóvel: o menu abre como gaveta e fecha ao navegar
  await page.setViewportSize({ width: 390, height: 820 });
  await expect(page.locator(".side")).toBeHidden();
  await page.getByRole("button", { name: "Menu", exact: true }).click();
  await expect(page.locator(".side")).toBeVisible();
  await shot(page, "13_menu_drawer_mobile");
  await page.locator(".side").getByRole("link", { name: "Frota" }).click();
  await expect(page.locator(".side")).toBeHidden();
});
