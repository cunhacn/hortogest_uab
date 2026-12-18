/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { defineConfig } from "@playwright/test";

// E2E da Gestão de Empresas contra a API real (tools/tenants-e2e.sh, catálogo hortogest_ops_e2e recriado antes da execução).
export default defineConfig({
  testDir: "e2e",
  timeout: 60_000,
  fullyParallel: false,
  workers: 1,
  reporter: [["list"]],
  use: {
    baseURL: process.env.HORTOGEST_URL ?? "http://localhost:5090",
    viewport: { width: 1440, height: 900 },
    locale: "pt-PT",
    timezoneId: "Africa/Luanda",
    screenshot: "only-on-failure",
    launchOptions: process.env.PW_CHROMIUM
      ? { executablePath: process.env.PW_CHROMIUM }
      : {},
  },
  outputDir: "e2e/.results",
});
