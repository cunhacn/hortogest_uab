/*
HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
Copyright (c) Carlos Cunha 2026
*/
import { defineConfig } from "vitest/config";
import react from "@vitejs/plugin-react";

// Em desenvolvimento a API corre em http://localhost:5080; o build vai para o wwwroot da API (mesma origem, cookies SameSite=Strict).
const api = process.env.HORTOGEST_API ?? "http://localhost:5080";
export default defineConfig({
  plugins: [react()],
  server: { port: 5173, proxy: { "/api": api, "/auth": api, "/health": api } },
  build: {
    outDir: "../backend/HortoGest.Api/wwwroot",
    emptyOutDir: true,
    sourcemap: true,
  },
  test: { environment: "jsdom", include: ["src/**/*.test.{ts,tsx}"] },
});
