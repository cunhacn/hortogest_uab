/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { expect, test } from "@playwright/test";
import { login, PASSWORD, shot } from "./auth";

// Multi-empresa (ADR-019/020, PLT-RF-013/014): escolha da empresa no ecrã de entrada, logótipo e troca de empresa
// sem nova palavra-passe; cada empresa vê apenas os seus dados.
test.describe.configure({ mode: "serial" });

test("ecrã de entrada pede a empresa e memoriza a escolha", async ({ page }) => {
  await page.goto("/");
  await expect(page.getByRole("heading", { name: "Escolha a empresa" })).toBeVisible();
  await expect(page.getByRole("button", { name: /^Hortomar/ })).toBeVisible();
  await expect(page.getByRole("button", { name: /^Pescangola/ })).toBeVisible();
  await shot(page, "40_company_picker");
  await page.getByLabel("Código da empresa").fill("nao-existe");
  await page.getByRole("button", { name: "Continuar" }).click();
  await expect(page.getByText(/Empresa desconhecida/)).toBeVisible();
  await page.getByLabel("Código da empresa").fill("pescangola");
  await page.getByRole("button", { name: "Continuar" }).click();
  await expect(page.getByTestId("tenant-card")).toContainText("Pescangola");
  await page.reload();
  await expect(page.getByTestId("tenant-card")).toContainText("Pescangola");           // escolha memorizada neste navegador
  await page.getByRole("button", { name: "Mudar de empresa" }).click();
  await expect(page.getByRole("heading", { name: "Escolha a empresa" })).toBeVisible();
});

test("quem não pertence à empresa não entra (mesmas credenciais)", async ({ page }) => {
  await login(page, "gestor");                                                           // ativa o 2FA do gestor na Hortomar
  await page.getByRole("button", { name: "Sair" }).click();
  await page.getByRole("button", { name: "Mudar de empresa" }).click();
  await page.getByRole("button", { name: /^Pescangola/ }).click();
  await page.getByLabel("Utilizador").fill("gestor");
  await page.getByLabel("Palavra-passe").fill(PASSWORD);
  await page.getByRole("button", { name: "Entrar" }).click();
  await expect(page.getByText("Utilizador, palavra-passe ou código inválidos.")).toBeVisible();
});

test("a Direção pertence às duas empresas e troca de empresa sem nova palavra-passe", async ({ page }) => {
  await login(page, "direcao", /^Pescangola/);
  await expect(page.locator(".side .foot")).toContainText("Pescangola");
  await page.getByRole("link", { name: /Frota/ }).first().click();
  await expect(page.getByText(/Hortomar I\b/)).toHaveCount(0);                          // a Pescangola não tem as embarcações da Hortomar
  await shot(page, "41_tenant_switch");
  await page.getByLabel("Empresa", { exact: true }).selectOption({ label: "Hortomar — Pescas e Comércio, Lda." });
  await expect(page.locator(".side .foot")).toContainText("Hortomar");
  await page.getByRole("link", { name: /Frota/ }).first().click();
  await expect(page.getByText(/Hortomar I\b/).first()).toBeVisible();
});
