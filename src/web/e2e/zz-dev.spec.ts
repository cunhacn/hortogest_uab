/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { test } from "@playwright/test";
import { login } from "./auth";

// Ferramenta de desenvolvimento: DEV_SCRIPT=ficheiro.mjs exporta uma função async (page, shot) que percorre o Estúdio.
test.skip(!process.env.DEV_SCRIPT, "sem DEV_SCRIPT");
test("dev", async ({ page }) => {
  test.setTimeout(600_000);
  page.setDefaultTimeout(10_000);
  const errors: string[] = [];
  page.on("console", (m) => { if (m.type() === "error") errors.push(`${page.url()} ${m.text()}`); });
  page.on("pageerror", (e) => errors.push(`${page.url()} ${e.message}`));
  await login(page, process.env.USER_LOGIN ?? "admin");
  const mod = await import(process.env.DEV_SCRIPT!);
  let n = 0;
  const shot = async (name: string) => { await page.waitForTimeout(500); await page.screenshot({ path: `${process.env.SHOTS_DIR ?? "/tmp"}/${String(++n).padStart(2, "0")}_${name}.png`, fullPage: true }); };
  try { await mod.default(page, shot); } finally { console.log("ERROS:\n" + errors.join("\n")); }
});
