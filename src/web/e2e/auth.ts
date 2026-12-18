/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, type Page } from "@playwright/test";
import { existsSync, readFileSync, writeFileSync } from "node:fs";
import { totp } from "./totp";

export const PASSWORD: string = process.env.HORTOGEST_DEMO_PASSWORD ?? (() => { throw new Error("Defina HORTOGEST_DEMO_PASSWORD (ver .env.example)"); })();
/** Chaves TOTP dos utilizadores já ativados nesta execução (ficheiro apagado por tools/e2e.sh ao recriar a base). */
// HG_TOTP_KEYS permite guardar as chaves fora da pasta de resultados (que o Playwright limpa em cada execução)
const KEYS = process.env.HG_TOTP_KEYS ? new URL(`file://${process.env.HG_TOTP_KEYS}`) : new URL("./.results/totp-keys.json", import.meta.url);
const load = (): Record<string, string> => (existsSync(KEYS) ? JSON.parse(readFileSync(KEYS, "utf8")) : {});
const shots = process.env.SHOTS_DIR;
export const shot = async (page: Page, name: string) => { if (shots) await page.screenshot({ path: `${shots}/${name}.png`, fullPage: true }); };

/** Escolhe a empresa no ecrã de entrada quando o endereço não a determina (multi-empresa, PLT-RF-013). */
export async function chooseCompany(page: Page, company: RegExp = /^Hortomar/) {
  await expect(page.getByRole("heading", { name: /Escolha a empresa|Iniciar sessão/ })).toBeVisible();
  if (await page.getByRole("heading", { name: "Escolha a empresa" }).isVisible()) {
    await page.getByRole("button", { name: company }).click();
  }
  await expect(page.getByTestId("tenant-card")).toContainText(company);
}

/** Primeiro acesso ativa o 2FA (PLTR-001); acessos seguintes pedem o código. */
export async function login(page: Page, user: string, company: RegExp = /^Hortomar/) {
  const keys = load();
  await page.goto("/");
  await chooseCompany(page, company);
  await page.getByLabel("Utilizador").fill(user);
  await page.getByLabel("Palavra-passe").fill(PASSWORD);
  if (!keys[user]) await shot(page, "01_login");
  await page.getByRole("button", { name: "Entrar" }).click();
  if (!keys[user]) {
    await expect(page.getByRole("heading", { name: "Ativar verificação em dois passos" })).toBeVisible();
    await expect(page.getByTestId("shared-key")).toHaveText(/[A-Z2-7]{16,}/);
    const key = (await page.getByTestId("shared-key").textContent())!.trim();
    writeFileSync(KEYS, JSON.stringify({ ...load(), [user]: key }));
    await shot(page, "02_2fa_setup");
    await page.getByLabel("Código gerado pela aplicação").fill(totp(key));
    await page.getByRole("button", { name: "Ativar" }).click();
    await expect(page.getByTestId("recovery-codes")).toBeVisible();
    await page.getByRole("button", { name: "Continuar" }).click();
  } else {
    await page.getByLabel(/Código de verificação/).fill(totp(keys[user], Date.now() + 30_000));
    await page.getByRole("button", { name: "Verificar" }).click();
  }
  await expect(page.getByRole("button", { name: "Sair" })).toBeVisible();
}
