/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, test, type Page } from "@playwright/test";
import { totp } from "./totp";

// Gestão de Empresas (ADR-021): operador com 2FA cria uma empresa (base de dados + dados de referência + 1.º administrador),
// carrega o logótipo, suspende/reativa e adiciona utilizadores.
test.describe.configure({ mode: "serial" });
const shots = process.env.SHOTS_DIR;
// credenciais do operador de demonstração: definidas pelo tools/tenants-e2e.sh (ou no .env), nunca no código
const USER = process.env.HORTOGEST_OPS_DEMO_USER ?? "operador";
const PASSWORD: string = process.env.HORTOGEST_OPS_DEMO_PASSWORD ?? (() => { throw new Error("Defina HORTOGEST_OPS_DEMO_PASSWORD (ver .env.example)"); })();
const shot = async (page: Page, name: string) => { if (shots) await page.screenshot({ path: `${shots}/${name}.png`, fullPage: true }); };
let key = "";
const code = `namibe-${Date.now().toString(36).slice(-4)}`;
const PNG = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==", "base64");

async function login(page: Page) {
  await page.goto("/");
  await page.getByLabel("Utilizador").fill(USER);
  await page.getByLabel("Palavra-passe").fill(PASSWORD);
  await page.getByRole("button", { name: "Entrar" }).click();
  if (!key) {
    await expect(page.getByTestId("shared-key")).toHaveText(/[A-Z2-7]{16,}/);
    key = (await page.getByTestId("shared-key").textContent())!.trim();
    await page.getByLabel("Código gerado pela aplicação").fill(totp(key));
    await page.getByRole("button", { name: "Ativar" }).click();
  } else {
    await page.getByLabel(/Código de verificação/).fill(totp(key, Date.now() + 30_000));
    await page.getByRole("button", { name: "Verificar" }).click();
  }
  await expect(page.getByRole("heading", { name: "Empresas" })).toBeVisible();
}

test("operador cria uma empresa com o primeiro administrador", async ({ page }) => {
  await login(page);
  await page.getByRole("button", { name: "+ Nova empresa" }).click();
  const dlg = page.getByRole("dialog", { name: "Nova empresa" });
  await dlg.getByLabel("Nome *").fill("Pescas do Namibe, Lda.");
  await dlg.getByLabel("Código *").fill(code);
  await dlg.getByLabel("NIF").fill(`54${Date.now().toString().slice(-8)}`);
  await dlg.getByLabel("Subdomínio").fill(code);
  await dlg.getByLabel("Utilizador *").fill(`admin.${code}`);
  await dlg.getByLabel("E-mail *").fill(`admin@${code}.ao`);
  await dlg.getByLabel("Nome", { exact: true }).fill("Administrador Namibe");
  await dlg.getByLabel("Palavra-passe inicial").fill(PASSWORD);
  await shot(page, "50_ops_new_tenant");
  await dlg.getByRole("button", { name: "Criar empresa" }).click();
  await expect(page.getByRole("heading", { name: "Pescas do Namibe, Lda." })).toBeVisible({ timeout: 30_000 });
  await expect(page.getByText("Ativa", { exact: true })).toBeVisible();
  await page.getByRole("tab", { name: /Utilizadores/ }).click();
  await expect(page.getByRole("cell", { name: new RegExp(`admin\\.${code}`) })).toBeVisible();
  await expect(page.getByText("Administrador", { exact: true })).toBeVisible();
});

test("logótipo, suspensão com motivo e reativação", async ({ page }) => {
  await login(page);
  await page.getByRole("cell", { name: /Pescas do Namibe/ }).click();
  await page.getByRole("tab", { name: "Logótipo" }).click();
  await page.getByLabel("Ficheiro do logótipo").setInputFiles({ name: "logo.png", mimeType: "image/png", buffer: PNG });
  await expect(page.getByText("Logótipo atualizado.")).toBeVisible();
  await expect(page.getByRole("button", { name: "Remover" })).toBeVisible();
  await page.getByRole("button", { name: "Suspender" }).click();
  const dlg = page.getByRole("dialog", { name: /Suspender/ });
  await expect(dlg.getByRole("button", { name: "Suspender" })).toBeDisabled();
  await dlg.getByLabel("Motivo *").fill("Contrato em renovação");
  await dlg.getByRole("button", { name: "Suspender" }).click();
  await expect(page.getByText(/Suspensa: Contrato em renovação/)).toBeVisible();
  await shot(page, "51_ops_tenant_suspended");
  await page.getByRole("button", { name: "Reativar" }).click();
  await expect(page.getByText("Empresa reativada.")).toBeVisible();
});

test("adiciona um utilizador e lista as empresas com o registo de operações", async ({ page }) => {
  await login(page);
  await page.getByRole("cell", { name: /Pescas do Namibe/ }).click();
  await page.getByRole("tab", { name: /Utilizadores/ }).click();
  await page.getByRole("button", { name: "+ Adicionar utilizador" }).click();
  const dlg = page.getByRole("dialog", { name: "Adicionar utilizador à empresa" });
  await dlg.getByLabel("Utilizador *").fill(`fin.${code}`);
  await dlg.getByLabel("E-mail *").fill(`fin@${code}.ao`);
  await dlg.getByLabel("Palavra-passe inicial").fill(PASSWORD);
  await dlg.getByLabel("Administrador da empresa").uncheck();
  await dlg.getByLabel("Financeiro").check();
  await dlg.getByRole("button", { name: "Adicionar" }).click();
  await expect(page.getByRole("cell", { name: new RegExp(`fin\\.${code}`) })).toBeVisible();
  await page.getByRole("button", { name: "‹ Empresas" }).click();
  await expect(page.getByRole("cell", { name: /Pescas do Namibe/ })).toBeVisible();
  await shot(page, "52_ops_tenants");
  await page.getByRole("link", { name: /Registo de operações/ }).click();
  await expect(page.getByRole("cell", { name: "PROVISIONED" }).first()).toBeVisible();
});
